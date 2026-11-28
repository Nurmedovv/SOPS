#!/bin/bash
# Set goal from terminal:  ./set_goal.sh 3 5
# Or double-click and type coordinates
X="${1:-}"
Y="${2:-}"
if [ -z "$X" ]; then
  echo "=== Set robot goal ==="
  read -p "Goal X: " X
  read -p "Goal Y: " Y
fi
source /opt/ros/foxy/setup.bash
echo "Publishing goal ($X, $Y) ..."
ros2 topic pub --once /goal_pose geometry_msgs/msg/PoseStamped \
  "{header: {frame_id: 'odom'}, pose: {position: {x: $X, y: $Y, z: 0.0}, orientation: {w: 1.0}}}"
echo "Goal set to ($X, $Y)"