# Лабораторная работа №4 — Автономная навигация робота (ROS 2)

**Вариант 3**: автономное движение по заданной траектории и обход статического препятствия.  
Пакет ROS 2 **`simple_nav`**: узел квадрата 2×2 м + узел объезда препятствий по лидару, миры Gazebo, launch-файлы, RViz.

Полная инструкция по сборке, демонстрациям и параметрам → **[Вариант3/README.md](Вариант3/README.md)**.  
Техническое описание проекта → **[Вариант3/ПРОЕКТ_ПОЛНОЕ_ОПИСАНИЕ.txt](Вариант3/ПРОЕКТ_ПОЛНОЕ_ОПИСАНИЕ.txt)**.  
Пояснительная записка → **[Вариант3/Пояснительная_записка_Вариант3.docx](Вариант3/Пояснительная_записка_Вариант3.docx)**.

---

## 📋 Условие

1. **Демо 1** — движение робота по траектории «квадрат 2×2 м» в среде без препятствий (конечный автомат: стороны, повороты 90°, остановки в углах).
2. **Демо 2** — движение из `(0,0)` в цель `(4,4)` с объездом статических препятствий по данным лидара (`/scan`).

Требования методички: Gazebo 11 + RViz2 + TurtleBot3 (`waffle_pi`), ROS 2 Foxy, демонстрация + пояснительная записка.

---

## 🛠 Стек технологий

<p align="left">
  <img src="https://img.shields.io/badge/ROS%202-22314E?style=for-the-badge&logo=ros&logoColor=white" alt="ROS 2" height="28"/>
  <img src="https://img.shields.io/badge/Foxy-22314E?style=for-the-badge&logo=ros&logoColor=white" alt="Foxy" height="28"/>
  <img src="https://img.shields.io/badge/Gazebo-FF8C00?style=for-the-badge&logoColor=white" alt="Gazebo" height="28"/>
  <img src="https://img.shields.io/badge/RViz2-8A2BE2?style=for-the-badge&logoColor=white" alt="RViz2" height="28"/>
  <img src="https://img.shields.io/badge/TurtleBot3-4E9A2F?style=for-the-badge&logoColor=white" alt="TurtleBot3" height="28"/>
  <img src="https://img.shields.io/badge/Python-3776AB?style=for-the-badge&logo=python&logoColor=white" alt="Python" height="28"/>
  <img src="https://img.shields.io/badge/Ubuntu-20.04-E95420?style=for-the-badge&logo=ubuntu&logoColor=white" alt="Ubuntu" height="28"/>
</p>

---

## 📚 Состав

| Элемент | Назначение |
|---------|------------|
| `simple_nav/square_path.py` | Узел 1: конечный автомат квадрата 2×2 |
| `simple_nav/obstacle_avoider.py` | Узел 2: `/scan` → цель (4,4), объезд препятствий |
| `launch/square.launch.py` | Демо 1 |
| `launch/avoid.launch.py` | Демо 2 (основная часть) |
| `launch/sim.launch.py` | Gazebo + robot_state_publisher + spawn |
| `worlds/empty_square.world` | Пустой мир (квадрат) |
| `worlds/obstacles.world` | 4 статических препятствия |
| `rviz/` | Конфигурации RViz |
| `scripts/control_panel.py` | Панель управления (tkinter) |
| `Пояснительная_записка_Вариант3.docx` | Отчёт |

### Топики ROS 2 (кратко)

| Топик | Тип | Роль |
|-------|-----|------|
| `/cmd_vel` | `Twist` | управление движением |
| `/scan` | `LaserScan` | данные лидара → объезд |
| `/odom` | `Odometry` | поза робота |
| `/goal_pose` | `PoseStamped` | цель из RViz |

---

## 📁 Структура

```
Lab4/
├── README.md
└── Вариант3/
    ├── README.md                 -- установка, сборка, демо, параметры
    ├── ПРОЕКТ_ПОЛНОЕ_ОПИСАНИЕ.txt
    ├── Пояснительная_записка_Вариант3.docx
    ├── КАК_ЗАПУСКАТЬ.md
    ├── rviz_camera.png
    └── simple_nav_ws/
        └── src/simple_nav/
            ├── package.xml, setup.py, setup.cfg
            ├── simple_nav/       -- square_path.py, obstacle_avoider.py
            ├── launch/           -- sim, square, avoid
            ├── worlds/           -- empty_square, obstacles
            ├── rviz/
            └── scripts/          -- control_panel, set_goal, add/rm_box
```

---

## 🚀 Запуск (кратко)

Среда: **Ubuntu 20.04 + ROS 2 Foxy** (VM или dual-boot; в WSL2 Gazebo капризен).

```bash
# однократная установка — см. Вариант3/README.md
sudo apt install -y ros-foxy-desktop ros-foxy-gazebo-ros-pkgs \
  ros-foxy-turtlebot3-gazebo ros-foxy-turtlebot3-description \
  ros-foxy-turtlebot3-teleop ros-foxy-rviz2

# сборка
cd ~/simple_nav_ws && source /opt/ros/foxy/setup.bash
colcon build --symlink-install
source install/setup.bash
export TURTLEBOT3_MODEL=waffle_pi

# демо 1 — квадрат 2×2
ros2 launch simple_nav square.launch.py

# демо 2 — цель + обход препятствий
ros2 launch simple_nav avoid.launch.py
```

Полный чек-лист «что показать на защите» — в **[Вариант3/README.md](Вариант3/README.md)**.

---

## ✅ Что сделано

- [x] Пакет ROS 2 `simple_nav` (ament_python)
- [x] Узел `square_path`: квадрат 2×2 м, остановки и повороты 90°
- [x] Узел `obstacle_avoider`: цель (4,4), объезд по `/scan` (сектор ±30°, SAFE_DIST)
- [x] Миры Gazebo: пустой + 4 препятствия
- [x] Launch-файлы `sim` / `square` / `avoid`, конфигурации RViz
- [x] Панель управления и вспомогательные скрипты
- [x] Пояснительная записка

---

## 👤 Автор

**Нурмедов Азат**  
Telegram: @fakevv | Instagram: nurmedovv | Email: azatnurmedovv2554@gmail.com

---
---

# Laboratory Work #4 — Autonomous Robot Navigation (ROS 2)

**Variant 3**: autonomous motion along a given trajectory and static obstacle avoidance.  
ROS 2 package **`simple_nav`**: a 2×2 m square node + a lidar-based obstacle avoidance node, Gazebo worlds, launch files, RViz.

Full build/demo instructions → **[Вариант3/README.md](Вариант3/README.md)**.

---

## 📋 Task

1. **Demo 1** — robot motion along a “2×2 m square” trajectory in an obstacle-free environment.
2. **Demo 2** — motion from `(0,0)` to goal `(4,4)` with avoidance of static obstacles using lidar (`/scan`).

Environment: Gazebo 11 + RViz2 + TurtleBot3 (`waffle_pi`), ROS 2 Foxy.

---

## 🛠 Tech Stack

<p align="left">
  <img src="https://img.shields.io/badge/ROS%202-22314E?style=for-the-badge&logo=ros&logoColor=white" alt="ROS 2" height="28"/>
  <img src="https://img.shields.io/badge/Gazebo-FF8C00?style=for-the-badge&logoColor=white" alt="Gazebo" height="28"/>
  <img src="https://img.shields.io/badge/RViz2-8A2BE2?style=for-the-badge&logoColor=white" alt="RViz2" height="28"/>
  <img src="https://img.shields.io/badge/TurtleBot3-4E9A2F?style=for-the-badge&logoColor=white" alt="TurtleBot3" height="28"/>
  <img src="https://img.shields.io/badge/Python-3776AB?style=for-the-badge&logo=python&logoColor=white" alt="Python" height="28"/>
  <img src="https://img.shields.io/badge/Ubuntu-20.04-E95420?style=for-the-badge&logo=ubuntu&logoColor=white" alt="Ubuntu" height="28"/>
</p>

---

## 🚀 Run

```bash
cd ~/simple_nav_ws && source /opt/ros/foxy/setup.bash
colcon build --symlink-install && source install/setup.bash
export TURTLEBOT3_MODEL=waffle_pi

ros2 launch simple_nav square.launch.py   # Demo 1
ros2 launch simple_nav avoid.launch.py    # Demo 2
```

---

## ✅ Done

- [x] ROS 2 package `simple_nav` (ament_python)
- [x] Square path node (2×2 m, corner pauses, 90° turns)
- [x] Obstacle avoider (goal 4,4, lidar sector ±30°)
- [x] Gazebo worlds, launch files, RViz configs
- [x] Control panel and helper scripts
- [x] Lab report (docx)

---

## 👤 Author

**Azat Nurmedov**  
Telegram: @fakevv | Instagram: nurmedovv | Email: azatnurmedovv2554@gmail.com
