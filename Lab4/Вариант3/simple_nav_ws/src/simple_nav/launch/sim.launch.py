import os

from ament_index_python.packages import get_package_share_directory
from launch import LaunchDescription
from launch.actions import DeclareLaunchArgument, IncludeLaunchDescription, SetEnvironmentVariable
from launch.launch_description_sources import PythonLaunchDescriptionSource
from launch.substitutions import LaunchConfiguration


def generate_launch_description():
    pkg = get_package_share_directory('simple_nav')
    tb3 = get_package_share_directory('turtlebot3_gazebo')
    gazebo_ros = get_package_share_directory('gazebo_ros')
    default_world = os.path.join(pkg, 'worlds', 'obstacles.world')

    # Robot (with gazebo_ros plugins) is included in the .world file via
    # model://turtlebot3_waffle_pi — no spawn_entity needed.
    # GAZEBO_PLUGIN_PATH must point at ROS 2 lib dir or model plugins
    # (diff_drive, ray, imu, camera) silently fail to load.
    # share/gazebo_ros -> share -> prefix (/opt/ros/foxy)
    prefix = os.path.dirname(os.path.dirname(get_package_share_directory('gazebo_ros')))
    ros_lib = os.path.join(prefix, 'lib')
    if not os.path.isdir(ros_lib):
        ros_lib = '/opt/ros/foxy/lib'

    model_env = os.environ.get('GAZEBO_MODEL_PATH', '')
    tb3_models = os.path.join(tb3, 'models')
    gazebo_model_path = tb3_models + (':' + model_env if model_env else '')

    plugin_env = os.environ.get('GAZEBO_PLUGIN_PATH', '')
    gazebo_plugin_path = ros_lib + (':' + plugin_env if plugin_env else '')

    use_sim_time = LaunchConfiguration('use_sim_time')
    world = LaunchConfiguration('world')

    return LaunchDescription([
        DeclareLaunchArgument(
            'use_sim_time', default_value='true',
            description='Use simulation (Gazebo) clock'),
        DeclareLaunchArgument(
            'world', default_value=default_world,
            description='Full path to the .world file'),

        SetEnvironmentVariable('GAZEBO_MODEL_PATH', gazebo_model_path),
        SetEnvironmentVariable('GAZEBO_PLUGIN_PATH', gazebo_plugin_path),

        IncludeLaunchDescription(
            PythonLaunchDescriptionSource(
                os.path.join(tb3, 'launch', 'robot_state_publisher.launch.py')
            ),
            launch_arguments={'use_sim_time': use_sim_time}.items(),
        ),

        IncludeLaunchDescription(
            PythonLaunchDescriptionSource(
                os.path.join(gazebo_ros, 'launch', 'gazebo.launch.py')
            ),
            launch_arguments={'world': world}.items(),
        ),
    ])
