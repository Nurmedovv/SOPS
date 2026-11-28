#!/bin/bash
# Add a box obstacle:  ./add_box.sh 2.5 3.0
# Or double-click and type coordinates
X="${1:-}"
Y="${2:-}"
S="${3:-0.5}"
if [ -z "$X" ]; then
  echo "=== Add box obstacle ==="
  read -p "Box X: " X
  read -p "Box Y: " Y
  read -p "Box size [0.5]: " S
  S="${S:-0.5}"
fi
source /opt/ros/foxy/setup.bash
export GAZEBO_MODEL_PATH=/opt/ros/foxy/share/turtlebot3_gazebo/models:$GAZEBO_MODEL_PATH
export GAZEBO_PLUGIN_PATH=/opt/ros/foxy/lib:$GAZEBO_PLUGIN_PATH
NAME="user_box_${RANDOM}"
SDF="/tmp/${NAME}.sdf"
cat > "$SDF" << EOF
<?xml version="1.0"?>
<sdf version="1.6">
  <model name="${NAME}">
    <static>true</static>
    <pose>${X} ${Y} 0.25 0 0 0</pose>
    <link name="link">
      <collision name="collision"><geometry><box><size>${S} ${S} 0.5</size></box></geometry></collision>
      <visual name="visual">
        <geometry><box><size>${S} ${S} 0.5</size></box></geometry>
        <material><ambient>0.9 0.5 0.1 1</ambient><diffuse>0.9 0.5 0.1 1</diffuse></material>
      </visual>
    </link>
  </model>
</sdf>
EOF
gz model --spawn-file "$SDF" --model-name "$NAME" 2>&1
echo "Box '$NAME' added at ($X, $Y) size=$S"