"""Demo 2: start -> goal with static obstacle avoidance (main part).

Goal can be set at launch:  ros2 launch simple_nav avoid.launch.py goal_x:=2 goal_y:=5
or clicked in RViz with the '2D Goal Pose' tool (publishes /goal_pose).
"""
import os

from ament_index_python.packages import get_package_share_directory
from launch import LaunchDescription
from launch.actions import DeclareLaunchArgument, IncludeLaunchDescription
from launch.launch_description_sources import PythonLaunchDescriptionSource
from launch.substitutions import LaunchConfiguration
from launch_ros.actions import Node


def generate_launch_description():
    pkg = get_package_share_directory('simple_nav')
    rviz_cfg = os.path.join(pkg, 'rviz', 'view.rviz')
    obstacles_world = os.path.join(pkg, 'worlds', 'obstacles.world')

    goal_x = LaunchConfiguration('goal_x')
    goal_y = LaunchConfiguration('goal_y')

    return LaunchDescription([
        DeclareLaunchArgument('goal_x', default_value='4.0',
                              description='Goal X in odom frame'),
        DeclareLaunchArgument('goal_y', default_value='4.0',
                              description='Goal Y in odom frame'),

        IncludeLaunchDescription(
            PythonLaunchDescriptionSource(
                os.path.join(pkg, 'launch', 'sim.launch.py')
            ),
            launch_arguments={'world': obstacles_world}.items(),
        ),
        Node(
            package='simple_nav',
            executable='obstacle_avoider',
            name='simple_obstacle_avoider',
            output='screen',
            parameters=[{
                'use_sim_time': True,
                'goal_x': goal_x,
                'goal_y': goal_y,
            }],
        ),
        Node(
            package='rviz2',
            executable='rviz2',
            name='rviz2',
            arguments=['-d', rviz_cfg],
            parameters=[{'use_sim_time': True}],
            output='screen',
        ),
    ])
