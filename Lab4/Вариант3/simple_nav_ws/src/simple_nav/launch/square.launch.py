"""Demo 1: square path 2x2 m in an EMPTY world (no obstacles)."""
import os

from ament_index_python.packages import get_package_share_directory
from launch import LaunchDescription
from launch.actions import IncludeLaunchDescription
from launch.launch_description_sources import PythonLaunchDescriptionSource
from launch_ros.actions import Node


def generate_launch_description():
    pkg = get_package_share_directory('simple_nav')
    rviz_cfg = os.path.join(pkg, 'rviz', 'view_square.rviz')  # no goal markers
    empty_world = os.path.join(pkg, 'worlds', 'empty_square.world')

    return LaunchDescription([
        IncludeLaunchDescription(
            PythonLaunchDescriptionSource(
                os.path.join(pkg, 'launch', 'sim.launch.py')
            ),
            launch_arguments={'world': empty_world}.items(),
        ),
        Node(
            package='simple_nav',
            executable='square_path',
            name='square_path_node',
            output='screen',
            parameters=[{'use_sim_time': True}],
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
