#!/usr/bin/env python3
"""simple_obstacle_avoider — Bug2-style goal navigation with wall following.

When the way to the goal is clear the robot drives straight at the goal.
When an obstacle blocks the +/-30 deg sector, it stops and follows the
obstacle perimeter (right-hand rule) until the goal is again on a clear
line and the robot has made progress.

States: SEEK_GOAL | FOLLOW_WALL
Markers: goal sphere + scanning sector fan (RViz).
"""
import math

import rclpy
from rclpy.node import Node
from geometry_msgs.msg import Twist, Point, PoseStamped
from std_msgs.msg import Float32
from sensor_msgs.msg import LaserScan
from nav_msgs.msg import Odometry
from visualization_msgs.msg import Marker

SAFE_DIST = 0.55
# corridor: walls on both sides, but a passage ahead even if < SAFE_DIST
CORRIDOR_SIDE_MAX = 1.5    # both sides walled within this -> corridor
CORRIDOR_FRONT_MIN = 0.30  # any gap this big ahead -> drive through
FOLLOW_DIST = 0.40          # keep obstacle this far on the right
SECTOR_HALF = math.radians(28.0)
LINEAR_SPEED = 0.11
TURN_SPEED = 0.55
GOAL_TOLERANCE = 0.35
HEADING_GAIN = 1.0
SIDE_GAIN = 1.2


def yaw_from_quaternion(q):
    siny_cosp = 2.0 * (q.w * q.z + q.x * q.y)
    cosy_cosp = 1.0 - 2.0 * (q.y * q.y + q.z * q.z)
    return math.atan2(siny_cosp, cosy_cosp)


def normalize_angle(a):
    while a > math.pi:
        a -= 2.0 * math.pi
    while a < -math.pi:
        a += 2.0 * math.pi
    return a


class ObstacleAvoider(Node):
    def __init__(self):
        super().__init__('simple_obstacle_avoider')
        self.pub_cmd = self.create_publisher(Twist, '/cmd_vel', 10)
        self.pub_goal = self.create_publisher(Marker, '/goal_marker', 10)
        self.pub_sector = self.create_publisher(Marker, '/scan_sector', 10)

        self.create_subscription(LaserScan, '/scan', self.scan_cb, 10)
        self.create_subscription(Odometry, '/odom', self.odom_cb, 10)
        # RViz toolbar '2D Goal Pose' publishes here
        self.create_subscription(PoseStamped, '/goal_pose', self.goal_pose_cb, 10)
        self.create_subscription(Float32, '/speed_scale', self.speed_cb, 10)
        self.speed_scale = 1.0

        self.declare_parameter('goal_x', 4.0)
        self.declare_parameter('goal_y', 4.0)
        self.goal_x = float(self.get_parameter('goal_x').value)
        self.goal_y = float(self.get_parameter('goal_y').value)

        self.scan = None
        self.x = 0.0
        self.y = 0.0
        self.yaw = 0.0
        self.got_odom = False

        self.state = 'SEEK_GOAL'
        self.clear_ticks = 0
        self.best_goal_dist = 1e9
        self.state_since = 0.0

        self.timer = self.create_timer(0.05, self.tick)
        self.marker_timer = self.create_timer(0.5, self.publish_markers)
        self.publish_markers()
        self.get_logger().info(
            'Avoider (wall-follow): goal ({:.1f}, {:.1f})'.format(self.goal_x, self.goal_y))

    # ---------------------------------------------------------------- data
    def odom_cb(self, msg):
        self.x = msg.pose.pose.position.x
        self.y = msg.pose.pose.position.y
        self.yaw = yaw_from_quaternion(msg.pose.pose.orientation)
        self.got_odom = True

    def scan_cb(self, msg):
        self.scan = msg

    def speed_cb(self, msg):
        self.speed_scale = max(0.2, min(3.0, float(msg.data)))
        self.get_logger().info('Speed scale x{:.2f}'.format(self.speed_scale))

    def goal_pose_cb(self, msg):
        self.goal_x = msg.pose.position.x
        self.goal_y = msg.pose.position.y
        self.best_goal_dist = 1e9
        self.get_logger().info('NEW GOAL: ({:.2f}, {:.2f})'.format(self.goal_x, self.goal_y))

    def passage_open(self, front):
        """True if we should drive forward: either clear, or a corridor
        (walls on both sides) with a gap ahead."""
        if front > SAFE_DIST:
            return True
        left = self._range_in(90.0, 30.0)
        right = self._range_in(-90.0, 30.0)
        if left < CORRIDOR_SIDE_MAX and right < CORRIDOR_SIDE_MAX:
            return front > CORRIDOR_FRONT_MIN
        return False

    def _range_in(self, center_deg, half_deg):
        """Mean of valid ranges in a sector around center_deg (robot frame)."""
        s = self.scan
        if s is None:
            return 10.0
        n = len(s.ranges)
        # TurtleBot3: index 0 is at angle_min (~ -135 deg), angle 0 is middle-ish
        # Compute indices from angle
        c = math.radians(center_deg)
        half = math.radians(half_deg)
        vals = []
        for i in range(n):
            ang = s.angle_min + i * s.angle_increment
            # normalize ang to robot forward = 0
            if abs(normalize_angle(ang - c)) <= half:
                r = s.ranges[i]
                if math.isfinite(r) and s.range_min < r < s.range_max:
                    vals.append(r)
        if not vals:
            return 10.0
        return sum(vals) / len(vals)

    def front_min(self):
        """Min range in +/-SECTOR_HALF."""
        s = self.scan
        if s is None:
            return 10.0
        n = len(s.ranges)
        best = 10.0
        for i in range(n):
            ang = s.angle_min + i * s.angle_increment
            if abs(normalize_angle(ang)) <= SECTOR_HALF:
                r = s.ranges[i]
                if math.isfinite(r) and s.range_min < r < s.range_max:
                    if r < best:
                        best = r
        return best

    def goal_dist(self):
        return math.hypot(self.goal_x - self.x, self.goal_y - self.y)

    # ---------------------------------------------------------------- FSM
    def set_state(self, s, why):
        if s != self.state:
            self.get_logger().info('-> {} ({})'.format(s, why))
            self.state = s
            self.state_since = self.get_clock().now().nanoseconds * 1e-9

    def tick(self):
        if not self.got_odom or self.scan is None:
            return

        gd = self.goal_dist()
        if gd < GOAL_TOLERANCE:
            self.pub_cmd.publish(Twist())
            self.get_logger().info(
                'GOAL REACHED ({:.2f}, {:.2f})'.format(self.x, self.y),
                throttle_duration_sec=10.0)
            return

        front = self.front_min()

        # hysteresis counters: avoid flicker SEEK<->FOLLOW
        if self.state == 'SEEK_GOAL':
            if self.passage_open(front):
                self.clear_ticks = 0
                self.drive_toward_goal()
            else:
                self.clear_ticks += 1
                if self.clear_ticks >= 3:          # really blocked
                    self.clear_ticks = 0
                    self.set_state('FOLLOW_WALL', 'blocked {:.2f}m'.format(front))
                else:
                    self.drive_toward_goal()
        else:  # FOLLOW_WALL
            if gd < self.best_goal_dist:
                self.best_goal_dist = gd

            goal_bearing = normalize_angle(
                math.atan2(self.goal_y - self.y, self.goal_x - self.x) - self.yaw)
            bearing_free = self._range_in(math.degrees(goal_bearing), 35.0) > SAFE_DIST

            if self.passage_open(front) and bearing_free:
                self.clear_ticks += 1
                if self.clear_ticks >= 8:          # stay on wall until really clear
                    self.clear_ticks = 0
                    self.set_state('SEEK_GOAL', 'path to goal clear')
                else:
                    self.follow_wall()
            else:
                self.clear_ticks = 0
                self.follow_wall()

    def follow_wall(self):
        """Right-hand wall follow: keep obstacle ~FOLLOW_DIST on the right."""
        s = self.scan
        if s is None:
            return
        right = self._range_in(-90.0, 30.0)
        front = self.front_min()
        left = self._range_in(90.0, 30.0)

        cmd = Twist()

        if front < SAFE_DIST and not self.passage_open(front):
            # really blocked -> turn toward the FREER side (not always left!)
            # turning left into a corridor wall caused endless 360 spins
            if left >= right:
                cmd.linear.x = 0.0
                cmd.angular.z = TURN_SPEED     # left is freer
            else:
                cmd.linear.x = 0.0
                cmd.angular.z = -TURN_SPEED    # right is freer
            self.pub_cmd.publish(cmd)
            return

        if front < SAFE_DIST and self.passage_open(front):
            # corridor: passage exists but far wall < SAFE_DIST -> drive through
            cmd.linear.x = LINEAR_SPEED * self.speed_scale
            desired = math.atan2(self.goal_y - self.y, self.goal_x - self.x)
            err = normalize_angle(desired - self.yaw)
            cmd.angular.z = max(-0.6, min(0.6, HEADING_GAIN * err))
            self.pub_cmd.publish(cmd)
            return

        # drive forward, adjust to keep right distance
        dist_err = right - FOLLOW_DIST  # >0: too far from wall -> steer right
        # if right side is very open (> 1.5m) we may have lost the wall -> steer right hard
        if right > 1.6:
            cmd.linear.x = LINEAR_SPEED * self.speed_scale * 0.7
            cmd.angular.z = -TURN_SPEED * 0.7   # steer right to re-acquire
        elif right < 0.22:
            # too close to wall on right -> steer left
            cmd.linear.x = LINEAR_SPEED * self.speed_scale * 0.6
            cmd.angular.z = TURN_SPEED * 0.8
        else:
            cmd.linear.x = LINEAR_SPEED * self.speed_scale
            # positive dist_err -> need to turn right (negative z)
            cmd.angular.z = max(-0.8, min(0.8, -SIDE_GAIN * dist_err))
        self.pub_cmd.publish(cmd)

    def drive_toward_goal(self):
        desired = math.atan2(self.goal_y - self.y, self.goal_x - self.x)
        err = normalize_angle(desired - self.yaw)
        cmd = Twist()
        cmd.linear.x = LINEAR_SPEED * self.speed_scale
        cmd.angular.z = max(-1.0, min(1.0, HEADING_GAIN * err))
        if abs(err) > math.pi / 3.0:
            cmd.linear.x = 0.0
        self.pub_cmd.publish(cmd)

    # -------------------------------------------------------------- markers
    def publish_markers(self):
        stamp = self.get_clock().now().to_msg()

        goal = Marker()
        goal.header.frame_id = 'odom'
        goal.header.stamp = stamp
        goal.ns = 'goal'
        goal.id = 0
        goal.type = Marker.SPHERE
        goal.action = Marker.ADD
        goal.pose.position.x = self.goal_x
        goal.pose.position.y = self.goal_y
        goal.pose.position.z = 0.1
        goal.pose.orientation.w = 1.0
        goal.scale.x = goal.scale.y = goal.scale.z = 0.45
        goal.color.r = 0.1
        goal.color.g = 1.0
        goal.color.b = 0.1
        goal.color.a = 0.9
        self.pub_goal.publish(goal)

        # vertical arrow from sky down to the goal (very visible)
        arrow = Marker()
        arrow.header.frame_id = 'odom'
        arrow.header.stamp = stamp
        arrow.ns = 'goal_arrow'
        arrow.id = 2
        arrow.type = Marker.ARROW
        arrow.action = Marker.ADD
        arrow.points.append(Point(x=self.goal_x, y=self.goal_y, z=2.5))
        arrow.points.append(Point(x=self.goal_x, y=self.goal_y, z=0.3))
        arrow.scale.x = 0.08
        arrow.scale.y = 0.18
        arrow.color.r = 0.1
        arrow.color.g = 1.0
        arrow.color.b = 0.1
        arrow.color.a = 0.85
        self.pub_goal.publish(arrow)

        # ground ring around the goal
        ring = Marker()
        ring.header.frame_id = 'odom'
        ring.header.stamp = stamp
        ring.ns = 'goal_ring'
        ring.id = 3
        ring.type = Marker.LINE_STRIP
        ring.action = Marker.ADD
        ring.pose.orientation.w = 1.0
        ring.scale.x = 0.05
        ring.color.r = 0.0
        ring.color.g = 1.0
        ring.color.b = 0.0
        ring.color.a = 0.9
        for k in range(33):
            a = 2.0 * math.pi * k / 32.0
            p = Point()
            p.x = self.goal_x + 0.45 * math.cos(a)
            p.y = self.goal_y + 0.45 * math.sin(a)
            p.z = 0.03
            ring.points.append(p)
        self.pub_goal.publish(ring)

        text = Marker()
        text.header.frame_id = 'odom'
        text.header.stamp = stamp
        text.ns = 'goal_label'
        text.id = 1
        text.type = Marker.TEXT_VIEW_FACING
        text.action = Marker.ADD
        text.pose.position.x = self.goal_x
        text.pose.position.y = self.goal_y
        text.pose.position.z = 0.5
        text.pose.orientation.w = 1.0
        text.scale.z = 0.25
        text.color.r = text.color.g = text.color.b = 1.0
        text.color.a = 1.0
        text.text = 'GOAL'
        self.pub_goal.publish(text)

        sector = Marker()
        sector.header.frame_id = 'odom'
        sector.header.stamp = stamp
        sector.ns = 'scan_sector'
        sector.id = 0
        sector.type = Marker.LINE_STRIP
        sector.action = Marker.ADD
        sector.pose.orientation.w = 1.0
        sector.scale.x = 0.03
        sector.color.r = 1.0
        sector.color.g = 0.6
        sector.color.b = 0.0
        sector.color.a = 1.0
        radius = SAFE_DIST
        sector.points.append(Point(x=self.x, y=self.y, z=0.05))
        steps = 12
        for i in range(steps + 1):
            a = self.yaw - SECTOR_HALF + (2.0 * SECTOR_HALF) * i / steps
            p = Point()
            p.x = self.x + radius * math.cos(a)
            p.y = self.y + radius * math.sin(a)
            p.z = 0.05
            sector.points.append(p)
        sector.points.append(Point(x=self.x, y=self.y, z=0.05))
        self.pub_sector.publish(sector)


def main(args=None):
    rclpy.init(args=args)
    node = ObstacleAvoider()
    try:
        rclpy.spin(node)
    except KeyboardInterrupt:
        pass
    finally:
        node.pub_cmd.publish(Twist())
        node.destroy_node()
        rclpy.try_shutdown()


if __name__ == '__main__':
    main()
