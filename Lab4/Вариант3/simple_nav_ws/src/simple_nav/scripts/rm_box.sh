#!/bin/bash
# Remove all user-added boxes
source /opt/ros/foxy/setup.bash
for n in $(gz model --list 2>/dev/null | grep user_box); do
  gz model --model-name "$n" --delete 2>/dev/null && echo "deleted $n"
done
# also common names
for n in box1 box2 mybox; do
  gz model --model-name "$n" --delete 2>/dev/null
done
echo "done"