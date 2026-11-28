from setuptools import setup
import os
from glob import glob

package_name = 'simple_nav'

setup(
    name=package_name,
    version='1.0.0',
    packages=[package_name],
    data_files=[
        ('share/ament_index/resource_index/packages',
            ['resource/' + package_name]),
        ('share/' + package_name, ['package.xml']),
        (os.path.join('share', package_name, 'launch'), glob('launch/*.py')),
        (os.path.join('share', package_name, 'worlds'), glob('worlds/*.world')),
        (os.path.join('share', package_name, 'rviz'), glob('rviz/*.rviz')),(os.path.join('share', package_name, 'scripts'), glob('scripts/*.sh')),
    ],
    install_requires=['setuptools'],
    zip_safe=True,
    maintainer='Student',
    maintainer_email='student@example.com',
    description='Autonomous square path and static obstacle avoidance for TurtleBot3',
    license='MIT',
    entry_points={
        'console_scripts': [
            'square_path = simple_nav.square_path:main',
            'obstacle_avoider = simple_nav.obstacle_avoider:main',
        ],
    },
)
