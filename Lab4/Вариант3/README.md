# Вариант 3 — Autonomous square path + obstacle avoidance

Пакет ROS 2 `simple_nav`: два узла (квадрат 2×2 м и объезд статических препятствий по лидару), миры Gazebo, launch-файлы, RViz.

## Что вам сделать (только проверка и показ)

### 0. Однократная установка (если ROS 2 / TurtleBot3 ещё не ставились)

Ubuntu 20.04 + ROS 2 Foxy (виртуалка или dual-boot; в WSL2 Gazebo капризен):

```bash
sudo apt update
sudo apt install -y ros-foxy-desktop python3-rosdep
sudo rosdep init 2>/dev/null; rosdep update
echo "source /opt/ros/foxy/setup.bash" >> ~/.bashrc
source ~/.bashrc

sudo apt install -y \
  ros-foxy-gazebo-ros-pkgs \
  ros-foxy-turtlebot3-gazebo \
  ros-foxy-turtlebot3-description \
  ros-foxy-turtlebot3-teleop \
  ros-foxy-rviz2

echo "export TURTLEBOT3_MODEL=waffle_pi" >> ~/.bashrc
source ~/.bashrc
```

### 1. Сборка пакета

Положите папку `simple_nav_ws` в домашний каталог, затем:

```bash
cd ~/simple_nav_ws
source /opt/ros/foxy/setup.bash
rosdep install --from-paths src -y --ignore-src   # optional
colcon build --symlink-install
source install/setup.bash
```

### 2. Демонстрация №1 — движение по квадрату 2×2 м (без препятствий)

```bash
cd ~/simple_nav_ws && source install/setup.bash
export TURTLEBOT3_MODEL=waffle_pi
ros2 launch simple_nav square.launch.py
```

**Что показать / проверить:**
- Gazebo: пустой мир, робот выезжает по стороне 2×2 м, на каждом углу **останавливается ~1 с**, разворачивается на 90°, после 4 сторон возвращается в старт;
- в консоли: логи `Corner N reached`, затем `Square path COMPLETE`;
- RViz: модель робота, скан лидара, зелёная сфера GOAL и оранжевый сектор ±30°.

### 3. Демонстрация №2 — цель + обход статических препятствий (основная часть)

Закройте окна Gazebo/RViz от демо 1, затем:

```bash
cd ~/simple_nav_ws && source install/setup.bash
export TURTLEBOT3_MODEL=waffle_pi
ros2 launch simple_nav avoid.launch.py
```

**Что показать / проверить:**
- Gazebo: мир с 4 препятствиями (красный/синий/зелёный боксы, жёлтая стена);
- робот стартует из (0,0) и едет к цели **(4, 4)** — зелёная сфера в RViz;
- перед препятствием (в секторе ±30° ближе 0.5 м) робот **останавливается и поворачивает** в сторону с большим просветом, затем продолжает;
- RViz: оранжевый веер ±30° перед роботом обновляется в реальном времени;
- в консоли: `Obstacle at … — turning to clearer side`, затем `GOAL REACHED (…)`.

### 4. Если что-то упало

Пришлите мне вывод:
```bash
ros2 launch simple_nav avoid.launch.py 2>&1 | tee /tmp/nav.log
```

## Структура

```
simple_nav_ws/src/simple_nav/
├── package.xml, setup.py, setup.cfg
├── simple_nav/
│   ├── square_path.py         # узел 1: квадрат 2×2
│   └── obstacle_avoider.py    # узел 2: /scan → цель (4,4)
├── launch/
│   ├── sim.launch.py          # Gazebo + robot_state_publisher + spawn
│   ├── square.launch.py       # demo 1
│   └── avoid.launch.py        # demo 2
├── worlds/
│   ├── empty_square.world     # пустой (для квадрата)
│   └── obstacles.world        # 4 статических препятствия
└── rviz/view.rviz
```

## Параметры (можно менять в коде)

| Параметр | Где | Значение |
|---|---|---|
| `SIDE_LENGTH` | square_path.py | 2.0 м |
| `CORNER_PAUSE_SEC` | square_path.py | 1.0 с |
| `GOAL_X, GOAL_Y` | obstacle_avoider.py | 4.0, 4.0 |
| `SAFE_DIST` | obstacle_avoider.py | 0.5 м |
| `SECTOR_HALF_ANGLE` | obstacle_avoider.py | ±30° |
