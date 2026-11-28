#!/usr/bin/env python3
"""square_path_node: robot drives a 2m x 2m square, stopping at corners.

States: SIDE_1..SIDE_4 (drive to corner), TURN_1..TURN_4 (pause + 90 deg turn),
DONE. Uses only /odom and /cmd_vel — no obstacle logic (clean environment only).
"""
import math

import rclpy
from rclpy.node import Node
from geometry_msgs.msg import Twist
from nav_msgs.msg import Odometry

SIDE_LENGTH = 2.0          # m
POSITION_TOLERANCE = 0.08  # m — considered "at corner"
CORNER_PAUSE_SEC = 1.0     # stop time at each corner
LINEAR_SPEED = 0.12        # m/s
ANGULAR_SPEED = 0.6        # rad/s while turning
YAW_TOLERANCE = 0.05       # rad — 90 deg turn done


def yaw_from_quaternion(q):
    siny_cosp = 2.0 * (q.w * q.z + q.x * q.y)
    cosy_cosp = 1.0 - 2.0 * (q.y * q.y + q.z * q.z)
    return math.atan2(siny_cosp, cosy_cosp)


class SquarePath(Node):
    def __init__(self):
        super().__init__('square_path_node')
        self.pub = self.create_publisher(Twist, '/cmd_vel', 10)
        self.create_subscription(Odometry, '/odom', self.odom_cb, 10)
        self.timer = self.create_timer(0.05, self.tick)

        self.x = 0.0
        self.y = 0.0
        self.yaw = 0.0
        self.got_odom = False

        # corners of the square: start at (0,0), CCW
        self.corners = [
            (SIDE_LENGTH, 0.0),
            (SIDE_LENGTH, SIDE_LENGTH),
            (0.0, SIDE_LENGTH),
            (0.0, 0.0),
        ]
        self.state = 'SIDE_1'   # SIDE_1..4, TURN_1..4, DONE
        self.side_index = 0
        self.pause_started = None
        self.target_yaw = 0.0

    def odom_cb(self, msg):
        self.x = msg.pose.pose.position.x
        self.y = msg.pose.pose.position.y
        self.yaw = yaw_from_quaternion(msg.pose.pose.orientation)
        self.got_odom = True

    def stop(self):
        self.pub.publish(Twist())

    def tick(self):
        if not self.got_odom:
            return

        if self.state == 'DONE':
            self.stop()
            return

        if self.state.startswith('SIDE'):
            self.drive_side()
        elif self.state.startswith('TURN'):
            self.turn_corner()

    def drive_side(self):
        tx, ty = self.corners[self.side_index]
        dist = math.hypot(tx - self.x, ty - self.y)

        if dist < POSITION_TOLERANCE:
            # arrived at corner -> pause, then turn
            self.stop()
            self.state = 'TURN_{}'.format(self.side_index + 1)
            self.pause_started = self.get_clock().now()
            # after side 1 heading is +x; each turn adds +90 deg
            self.target_yaw = normalize_angle((self.side_index + 1) * math.pi / 2.0)
            self.get_logger().info(
                'Corner {} reached, pausing {:.1f}s'.format(
                    self.side_index + 1, CORNER_PAUSE_SEC))
            return

        desired = math.atan2(ty - self.y, tx - self.x)
        err = normalize_angle(desired - self.yaw)

        cmd = Twist()
        cmd.linear.x = LINEAR_SPEED
        cmd.angular.z = max(-1.0, min(1.0, 1.5 * err))
        self.pub.publish(cmd)

    def turn_corner(self):
        now = self.get_clock().now()
        elapsed = (now - self.pause_started).nanoseconds * 1e-9

        if elapsed < CORNER_PAUSE_SEC:
            self.stop()
            return

        yaw_err = normalize_angle(self.target_yaw - self.yaw)
        if abs(yaw_err) < YAW_TOLERANCE:
            self.stop()
            if self.side_index == 3:
                self.state = 'DONE'
                self.get_logger().info('Square path COMPLETE — robot back at start')
            else:
                self.side_index += 1
                self.state = 'SIDE_{}'.format(self.side_index + 1)
                self.get_logger().info('Side {}'.format(self.side_index + 1))
            return

        cmd = Twist()
        cmd.angular.z = ANGULAR_SPEED if yaw_err > 0 else -ANGULAR_SPEED
        self.pub.publish(cmd)


def normalize_angle(a):
    while a > math.pi:
        a -= 2.0 * math.pi
    while a < -math.pi:
        a += 2.0 * math.pi
    return a


def main(args=None):
    rclpy.init(args=args)
    node = SquarePath()
    try:
        rclpy.spin(node)
    except KeyboardInterrupt:
        pass
    finally:
        node.stop()
        node.destroy_node()
        rclpy.try_shutdown()


if __name__ == '__main__':
    main()
