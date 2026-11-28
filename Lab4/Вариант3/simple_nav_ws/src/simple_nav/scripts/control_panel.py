#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""Robot Control Panel v4 — smooth UI.

Fixes slider lag: commands are sent on mouse-release only.
Redraws only when something actually changed.
"""
import math
import queue
import random
import subprocess
import threading
import time
import tkinter as tk
from tkinter import ttk

W = "/home/ros/simple_nav_ws"
ENV_BASH = (
    "source /opt/ros/foxy/setup.bash && "
    "source {}/install/setup.bash && "
    "export TURTLEBOT3_MODEL=waffle_pi && "
    "export DISPLAY=:0 && "
    "export GAZEBO_PLUGIN_PATH=/opt/ros/foxy/lib:$GAZEBO_PLUGIN_PATH && "
    "export GAZEBO_MODEL_PATH=/opt/ros/foxy/share/turtlebot3_gazebo/models:$GAZEBO_MODEL_PATH"
).format(W)

VIEW_X0, VIEW_X1 = -1.2, 6.2
VIEW_Y0, VIEW_Y1 = -1.2, 6.2
CW, CH = 430, 430

# robot triangle template (forward = +x)
_TRI = [(1.2, 0.0), (-0.7, 0.75), (-0.5, 0.0), (-0.7, -0.75)]


class Panel(tk.Tk):
    def __init__(self):
        super().__init__()
        self.title("Robot Control Panel")
        self.geometry("780x540")
        self.configure(bg="#f0f2f5")
        self.resizable(False, False)

        self.mode = tk.StringVar(value="goal")
        self.box_size = tk.DoubleVar(value=0.5)
        self.speed = tk.DoubleVar(value=1.0)
        self.goal = [4.0, 4.0]
        self.robot = [0.0, 0.0, 0.0]
        self.boxes = []
        self.drag = None
        self._dirty = True
        self._last_robot = None
        self._last_goal = None
        self._last_speed = None
        self.cmd_q = queue.Queue()

        self._build()
        self._draw_static()
        self._set_demo_mode(None)
        self._create_movers()
        self._start_workers()
        self.after(40, self._tick)

    # ---------------------------------------------------------------- UI
    def _build(self):
        style = ttk.Style(self)
        style.configure("TLabelframe.Label", font=("Arial", 10, "bold"))
        style.configure("TButton", font=("Arial", 10), padding=4)
        style.configure("TRadiobutton", font=("Arial", 10))

        left = ttk.Frame(self)
        left.pack(side="left", fill="both", expand=True, padx=10, pady=10)

        ttk.Label(left, text="Карта мира",
                  font=("Arial", 13, "bold")).pack(anchor="w")
        ttk.Label(left, foreground="#666",
                  text="клик — поставить  ·  потянуть — перенести"
                  ).pack(anchor="w")

        self.canvas = tk.Canvas(left, width=CW, height=CH, bg="#fbfcfe",
                                highlightthickness=2, highlightbackground="#c5cdd8",
                                cursor="crosshair")
        self.canvas.pack(pady=6)
        self.canvas.bind("<Button-1>", self.on_click)
        self.canvas.bind("<B1-Motion>", self.on_drag)
        self.canvas.bind("<ButtonRelease-1>", self.on_release)

        # legend
        lg = ttk.Frame(left)
        lg.pack(fill="x", pady=2)
        items = [("#2980b9", "робот"), ("#2ecc71", "цель"),
                 ("#c0392b", "препятствие"), ("#e67e22", "моя коробка")]
        for color, text in items:
            box = tk.Canvas(lg, width=12, height=12, bg=color,
                            highlightthickness=0)
            box.pack(side="left", padx=(8, 2))
            ttk.Label(lg, text=text).pack(side="left")

        right = ttk.Frame(self, width=300)
        right.pack(side="right", fill="y", padx=(0, 12), pady=12)

        mf = ttk.LabelFrame(right, text="1 · Что кладём кликом")
        mf.pack(fill="x", pady=5)
        ttk.Radiobutton(mf, text="  ЦЕЛЬ (зелёный круг)",
                        variable=self.mode, value="goal").pack(anchor="w", padx=8, pady=2)
        ttk.Radiobutton(mf, text="  КОРОБКУ (оранжевый)",
                        variable=self.mode, value="box").pack(anchor="w", padx=8, pady=2)

        bf = ttk.LabelFrame(right, text="2 · Размер коробки")
        bf.pack(fill="x", pady=5)
        self.size_lbl = ttk.Label(bf, text="0.5 м", font=("Arial", 10))
        self.size_lbl.pack(anchor="e", padx=8)
        tk.Scale(bf, from_=0.2, to=1.5, resolution=0.1, orient="horizontal",
                 variable=self.box_size, highlightthickness=0,
                 command=self._on_size_slide).pack(fill="x", padx=6, pady=2)

        sf = ttk.LabelFrame(right, text="3 · Скорость")
        sf.pack(fill="x", pady=5)
        self.spd_lbl = ttk.Label(sf, text="x1.0", font=("Arial", 10))
        self.spd_lbl.pack(anchor="e", padx=8)
        self.spd_scale = tk.Scale(sf, from_=0.3, to=2.5, resolution=0.1,
                                  orient="horizontal", variable=self.speed,
                                  highlightthickness=0,
                                  command=self._on_speed_slide)
        self.spd_scale.pack(fill="x", padx=6, pady=2)
        # send command only on release -> no lag while dragging
        self.spd_scale.bind("<ButtonRelease-1>", self._send_speed)

        df = ttk.LabelFrame(right, text="4 · Запуск")
        df.pack(fill="x", pady=5)
        ttk.Button(df, text="Demo 1 — квадрат 2x2",
                   command=self.run_demo1).pack(fill="x", padx=8, pady=3)
        ttk.Button(df, text="Demo 2 — объезд препятствий",
                   command=self.run_demo2).pack(fill="x", padx=8, pady=3)
        ttk.Button(df, text="СТОП всё",
                   command=self.stop_all).pack(fill="x", padx=8, pady=3)

        rf = ttk.LabelFrame(right, text="5 · Коробки")
        rf.pack(fill="x", pady=5)
        ttk.Button(rf, text="Удалить мои коробки",
                   command=self.rm_boxes).pack(fill="x", padx=8, pady=3)

        lgf = ttk.LabelFrame(right, text="Лог")
        lgf.pack(fill="both", expand=True, pady=5)
        self.logbox = tk.Text(lgf, height=5, width=34, state="disabled",
                              background="#ffffff", font=("Consolas", 9),
                              relief="flat")
        self.logbox.pack(fill="both", expand=True, padx=4, pady=4)

    # ------------------------------------------------------------ mapping
    def w2c(self, x, y):
        return ((x - VIEW_X0) / (VIEW_X1 - VIEW_X0) * CW,
                CH - (y - VIEW_Y0) / (VIEW_Y1 - VIEW_Y0) * CH)

    def c2w(self, px, py):
        return (VIEW_X0 + px / CW * (VIEW_X1 - VIEW_X0),
                VIEW_Y0 + (CH - py) / CH * (VIEW_Y1 - VIEW_Y0))

    def _draw_static(self):
        c = self.canvas
        # soft grid
        for gx in range(-1, 7):
            x1, y1 = self.w2c(gx, VIEW_Y0)
            x2, y2 = self.w2c(gx, VIEW_Y1)
            c.create_line(x1, y1, x2, y2, fill="#e3e8ef", tags="static")
            c.create_text(x1 + 2, CH - 8, text=str(gx), anchor="sw",
                          fill="#9aa5b1", font=("Arial", 8), tags="static")
        for gy in range(-1, 7):
            x1, y1 = self.w2c(VIEW_X0, gy)
            x2, y2 = self.w2c(VIEW_X1, gy)
            c.create_line(x1, y1, x2, y2, fill="#e3e8ef", tags="static")
            c.create_text(6, y1 - 2, text=str(gy), anchor="nw",
                          fill="#9aa5b1", font=("Arial", 8), tags="static")

        ox, oy = self.w2c(VIEW_X0, 0)
        ex, _ = self.w2c(VIEW_X1, 0)
        c.create_line(ox, oy, ex, oy, fill="#e74c3c", width=2.5,
                      arrow="last", arrowshape=(10, 12, 5), tags="static")
        c.create_text(ex - 16, oy - 14, text="X", fill="#e74c3c",
                      font=("Arial", 13, "bold"), tags="static")
        _, oy2 = self.w2c(0, VIEW_Y0)
        _, ey = self.w2c(0, VIEW_Y1)
        c.create_line(ox, oy2, ox, ey, fill="#27ae60", width=2.5,
                      arrow="last", arrowshape=(10, 12, 5), tags="static")
        c.create_text(ox + 12, ey + 8, text="Y", fill="#27ae60",
                      font=("Arial", 13, "bold"), tags="static")
        c.create_text(ox + 8, oy + 8, text="(0,0)", fill="#7f8c8d",
                      font=("Arial", 9), anchor="nw", tags="static")

        # static boxes (only visible for Demo 2) + label
        self.demo_label = c.create_text(CW // 2, 16, text="",
                                        fill="#c0392b",
                                        font=("Arial", 11, "bold"),
                                        tags="static")
        for (bx, by, s) in [(2.0, 2.0, 0.6), (3.0, 1.4, 0.5)]:
            x1, y1 = self.w2c(bx - s / 2, by + s / 2)
            x2, y2 = self.w2c(bx + s / 2, by - s / 2)
            c.create_rectangle(x1 + 3, y1 + 3, x2 + 3, y2 + 3,
                               fill="#d5d8dc", outline="", tags="demo2box")
            c.create_rectangle(x1, y1, x2, y2, fill="#c0392b",
                               outline="#922b21", width=1, tags="demo2box")

    def _create_movers(self):
        c = self.canvas
        self.goal_ring = c.create_oval(0, 0, 1, 1, outline="#58d68d",
                                       width=2, dash=(4, 3), tags="goal")
        self.goal_oval = c.create_oval(0, 0, 1, 1, fill="#58d68d",
                                       outline="#1e8449", width=2, tags="goal")
        self.goal_text = c.create_text(0, 0, text="GOAL", fill="#145a32",
                                       font=("Arial", 9, "bold"), tags="goal")
        self.robot_poly = c.create_polygon(0, 0, 1, 1, 2, 2, 3, 3,
                                           fill="#5dade2", outline="#1a5276",
                                           width=1, tags="robot")
        self.robot_text = c.create_text(0, 0, text="ROBOT", fill="#1a5276",
                                        font=("Arial", 8, "bold"), tags="robot")

    # ------------------------------------------------------------ tick
    def _tick(self):
        if self._last_robot != tuple(round(v, 3) for v in self.robot) or self._dirty:
            self._update_robot()
            self._last_robot = tuple(round(v, 3) for v in self.robot)
        g = tuple(round(v, 3) for v in self.goal)
        if self._last_goal != g or self._dirty:
            self._update_goal()
            self._last_goal = g
        self._dirty = False
        self.after(50, self._tick)

    def _update_goal(self):
        gx, gy = self.goal
        px, py = self.w2c(gx, gy)
        r = 14
        self.canvas.coords(self.goal_ring, px - r - 7, py - r - 7, px + r + 7, py + r + 7)
        self.canvas.coords(self.goal_oval, px - r, py - r, px + r, py + r)
        self.canvas.coords(self.goal_text, px, py - 30)
        self.canvas.itemconfig(self.goal_text,
                               text="ЦЕЛЬ ({:.1f}, {:.1f})".format(gx, gy))

    def _update_robot(self):
        rx, ry, yaw = self.robot
        px, py = self.w2c(rx, ry)
        a = -yaw
        ca, sa = math.cos(a), math.sin(a)
        pts = []
        for (dx, dy) in _TRI:
            pts += [px + 14 * (ca * dx - sa * dy),
                    py - 14 * (sa * dx + ca * dy)]
        self.canvas.coords(self.robot_poly, *pts)
        self.canvas.coords(self.robot_text, px, py + 24)

    def _draw_user_box(self, item):
        oid, bx, by, s = item[0], item[1], item[2], item[3]
        x1, y1 = self.w2c(bx - s / 2, by + s / 2)
        x2, y2 = self.w2c(bx + s / 2, by - s / 2)
        if len(item) > 4:
            self.canvas.coords(item[4], x1 + 3, y1 + 3, x2 + 3, y2 + 3)
            self.canvas.coords(item[5], x1, y1, x2, y2)
        else:
            sh = self.canvas.create_rectangle(x1 + 3, y1 + 3, x2 + 3, y2 + 3,
                                              fill="#d5d8dc", outline="",
                                              tags=("box",))
            cid = self.canvas.create_rectangle(x1, y1, x2, y2, fill="#e67e22",
                                               outline="#b9770e", width=1,
                                               tags=("box", oid))
            item.append(sh)
            item.append(cid)

    def _redraw_boxes(self):
        self.canvas.delete("box")
        for it in self.boxes:
            del it[4:]
            self._draw_user_box(it)

    # ------------------------------------------------------------ mouse
    def _hit_goal(self, ev):
        gx, gy = self.goal
        px, py = self.w2c(gx, gy)
        return math.hypot(ev.x - px, ev.y - py) < 20

    def _hit_box(self, ev):
        for i, it in enumerate(self.boxes):
            px, py = self.w2c(it[1], it[2])
            if math.hypot(ev.x - px, ev.y - py) < max(16, 16 * it[3]):
                return i
        return None

    def on_click(self, ev):
        if self._hit_goal(ev):
            self.drag = ("goal", None); return
        i = self._hit_box(ev)
        if i is not None:
            self.drag = ("box", i); return
        wx, wy = self.c2w(ev.x, ev.y)
        if self.mode.get() == "goal":
            self.set_goal(wx, wy)
        else:
            self.add_box(wx, wy, self.box_size.get())

    def on_drag(self, ev):
        if not self.drag:
            return
        wx, wy = self.c2w(ev.x, ev.y)
        kind, idx = self.drag
        if kind == "goal":
            self.goal = [wx, wy]
            self._update_goal()
        else:
            self.boxes[idx][1], self.boxes[idx][2] = wx, wy
            self._draw_user_box(self.boxes[idx])

    def on_release(self, ev):
        if not self.drag:
            return
        kind, idx = self.drag
        wx, wy = self.c2w(ev.x, ev.y)
        if kind == "goal":
            self.set_goal(wx, wy)
        else:
            self.move_box(self.boxes[idx][0], wx, wy)
        self.drag = None

    # ------------------------------------------------------------ sliders
    def _on_size_slide(self, v):
        self.size_lbl.config(text="{:.1f} м".format(float(v)))

    def _on_speed_slide(self, v):
        self.spd_lbl.config(text="x{:.1f}".format(float(v)))   # only label

    def _send_speed(self, _ev=None):
        v = float(self.speed.get())
        self.cmd_q.put(("speed", v))
        self.log("Скорость x{:.1f}".format(v))

    # ------------------------------------------------------------ actions
    def log(self, msg):
        self.logbox.configure(state="normal")
        self.logbox.insert("end", msg + "\n")
        self.logbox.see("end")
        self.logbox.configure(state="disabled")

    def run(self, cmd):
        self.cmd_q.put(("sh", cmd))
        self.log("CMD: " + cmd.split(">")[0][-60:])

    def _set_demo_mode(self, mode):
        # mode: 'square' | 'avoid' | None
        # goal is only for Demo 2 — Demo 1 must have NO goal
        c = self.canvas
        if mode == "avoid":
            c.itemconfigure("demo2box", state="normal")
            c.itemconfigure("goal", state="normal")
            c.itemconfigure(self.demo_label, text="Demo 2 — цель и препятствия",
                            state="normal")
        elif mode == "square":
            c.itemconfigure("demo2box", state="hidden")
            c.itemconfigure("goal", state="hidden")
            c.itemconfigure(self.demo_label,
                            text="Demo 1 — квадрат 2×2, цели НЕТ",
                            state="normal")
        else:
            c.itemconfigure("demo2box", state="hidden")
            c.itemconfigure("goal", state="hidden")
            c.itemconfigure(self.demo_label, text="", state="hidden")

    def _kill_sim(self):
        """Kill all sim nodes/processes until clean (retry loop)."""
        script = (
            "for i in 1 2 3 4 5 6; do "
            "pkill -9 -f 'ros2 launch' 2>/dev/null; "
            "pkill -9 -f 'lib/simple_nav' 2>/dev/null; "
            "pkill -9 -f square_path 2>/dev/null; "
            "pkill -9 -f obstacle_avoider 2>/dev/null; "
            "pkill -9 -f robot_state_publisher 2>/dev/null; "
            "pkill -9 -f gzserver 2>/dev/null; "
            "pkill -9 -f gzclient 2>/dev/null; "
            "pkill -9 -f rviz2 2>/dev/null; "
            "pkill -9 -f gazebo 2>/dev/null; "
            "pkill -9 -f spawn_entity 2>/dev/null; "
            "sleep 0.6; "
            "if ! pgrep -f 'lib/simple_nav|ros2 launch|gzserver' >/dev/null; then break; fi; "
            "done"
        )
        subprocess.run(["/bin/bash", "-c", script],
                       stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)

    def _clear_boxes(self, reason=""):
        for it in self.boxes:
            self.run("source /opt/ros/foxy/setup.bash; gz model --model-name {} --delete 2>/dev/null".format(it[0]))
        self.boxes = []
        self._redraw_boxes()
        if reason:
            self.log(reason)

    def run_demo1(self):
        self._kill_sim()
        self._clear_boxes()
        cmd = "nohup bash -c '" + ENV_BASH + "; cd " + W + " && ros2 launch simple_nav square.launch.py' > /home/ros/demo1.log 2>&1 &"
        self.run(cmd)
        self._set_demo_mode("square")
        self.log("Demo 1 — квадрат, цели и коробок нет")

    def run_demo2(self):
        self._kill_sim()
        self._clear_boxes()
        cmd = "nohup bash -c '" + ENV_BASH + "; cd " + W + " && ros2 launch simple_nav avoid.launch.py' > /home/ros/demo2.log 2>&1 &"
        self.run(cmd)
        self._set_demo_mode("avoid")
        self.log("Demo 2 — дождитесь Gazebo, потом ставьте коробки")

    def stop_all(self):
        self.run("killall -9 gzserver gzclient rviz2 2>/dev/null; pkill -9 -f 'ros2 launch' 2>/dev/null; pkill -9 -f square_path 2>/dev/null; pkill -9 -f obstacle_avoider 2>/dev/null")
        self.log("Всё остановлено")

    def set_goal(self, x, y):
        self.goal = [round(x, 2), round(y, 2)]
        self._update_goal()
        msg = ("ros2 topic pub --once /goal_pose geometry_msgs/msg/PoseStamped "
               "\"{header: {frame_id: 'odom'}, pose: {position: {x: %.2f, y: %.2f, z: 0.0}, orientation: {w: 1.0}}}\""
               % (x, y))
        self.run(ENV_BASH + " && " + msg)
        self.log("ЦЕЛЬ: ({:.2f}, {:.2f})".format(x, y))

    def add_box(self, x, y, s):
        # Gazebo must be running or the box exists only on the panel map
        rc = subprocess.run(["/bin/bash", "-c", "pgrep -x gzserver >/dev/null"],
                            stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL).returncode
        if rc != 0:
            self.log("ОШИБКА: Gazebo не запущен — сначала Demo 2!")
            return
        name = "user_box_{}".format(random.randint(1000, 9999))
        sdf = "/tmp/{}.sdf".format(name)
        open(sdf, "w").write("""<?xml version="1.0"?>
<sdf version="1.6"><model name="{n}"><static>true</static>
<pose>{x} {y} 0.25 0 0 0</pose><link name="link">
<collision name="c"><geometry><box><size>{s} {s} 0.5</size></box></geometry></collision>
<visual name="v"><geometry><box><size>{s} {s} 0.5</size></box></geometry>
<material><ambient>0.9 0.5 0.1 1</ambient><diffuse>0.9 0.5 0.1 1</diffuse></material>
</visual></link></model></sdf>
""".format(n=name, x=x, y=y, s=s))
        cmd = ("export GAZEBO_MODEL_PATH=/opt/ros/foxy/share/turtlebot3_gazebo/models:$GAZEBO_MODEL_PATH; "
               "out=$(gz model --spawn-file {sdf} --model-name {n} -x {x} -y {y} -z 0.25 2>&1); "
               "echo \"$out\" >> /home/ros/panel_gz.log; "
               "echo \"$out\" | grep -qiE 'error|unable|not running' && exit 1; exit 0"
               ).format(sdf=sdf, n=name, x=x, y=y)
        r = subprocess.run(["/bin/bash", "-c", cmd],
                           stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
        out = r.stdout.decode(errors="replace").strip()
        if r.returncode != 0 or "Unable" in out or "Err" in out:
            self.log("ОШИБКА спавна: " + (out[:70] or "код " + str(r.returncode)))
            return
        item = [name, x, y, s]
        self._draw_user_box(item)
        self.boxes.append(item)
        self.log("КОРОБКА OK в ({:.1f},{:.1f}) — видна в Gazebo".format(x, y))
        self._publish_box_markers()

    def move_box(self, name, x, y):
        self.run("source /opt/ros/foxy/setup.bash; gz model --model-name {n} -x {x} -y {y} 2>&1".format(n=name, x=x, y=y))
        self.log("Коробка -> ({:.1f},{:.1f})".format(x, y))

    def _publish_box_markers(self):
        """Publish cube markers for user boxes so they show in RViz."""
        lines = [
            "import rclpy, time",
            "from visualization_msgs.msg import Marker",
            "rclpy.init()",
            "n = rclpy.create_node('user_box_markers')",
            "pub = n.create_publisher(Marker, '/user_box_markers', 10)",
        ]
        for i, it in enumerate(self.boxes):
            lines += [
                "m = Marker()",
                "m.header.frame_id = 'odom'",
                "m.ns = 'ub'",
                "m.id = %d" % i,
                "m.type = Marker.CUBE",
                "m.action = Marker.ADD",
                "m.pose.position.x = %f" % it[1],
                "m.pose.position.y = %f" % it[2],
                "m.pose.position.z = 0.25",
                "m.pose.orientation.w = 1.0",
                "m.scale.x = %f" % it[3],
                "m.scale.y = %f" % it[3],
                "m.scale.z = 0.5",
                "m.color.r = 0.9",
                "m.color.g = 0.5",
                "m.color.b = 0.1",
                "m.color.a = 1.0",
                "pub.publish(m)",
                "time.sleep(0.05)",
            ]
        lines.append("time.sleep(0.4)")
        py = "; ".join(lines)
        self.run(ENV_BASH + ' && python3 -c "' + py + '"')

    def rm_boxes(self):
        for it in self.boxes:
            self.run("source /opt/ros/foxy/setup.bash; gz model --model-name {} --delete 2>/dev/null".format(it[0]))
        self.boxes = []
        self._redraw_boxes()
        self.log("Коробки удалены")

    # ------------------------------------------------------------ workers
    def _start_workers(self):
        def sh_worker():
            while True:
                kind, payload = self.cmd_q.get()
                try:
                    if kind == "sh":
                        # not a login shell; payload itself sources ROS
                        with open("/home/ros/panel_cmds.log", "a") as f:
                            f.write(time.strftime("%H:%M:%S") + " RUN: " + payload[:160] + "\n")
                        subprocess.Popen(["/bin/bash", "-c", payload])
                    elif kind == "speed":
                        cmd = ENV_BASH + " && ros2 topic pub --once /speed_scale std_msgs/msg/Float32 \"data: %.1f\"" % payload
                        subprocess.Popen(["/bin/bash", "-c", cmd])
                except Exception as e:
                    with open("/home/ros/panel_cmds.log", "a") as f:
                        f.write("ERR " + str(e) + "\n")

        def ros_worker():
            try:
                import os
                import sys
                # rclpy native lib lives in /opt/ros/foxy/lib
                libdir = '/opt/ros/foxy/lib'
                prev = os.environ.get('LD_LIBRARY_PATH', '')
                os.environ['LD_LIBRARY_PATH'] = libdir + (':' + prev if prev else '')
                for pth in (libdir + '/python3.8/site-packages',
                            W + '/install/simple_nav/lib/python3.8/site-packages'):
                    if pth not in sys.path:
                        sys.path.insert(0, pth)
                import rclpy
                from rclpy.node import Node
                from nav_msgs.msg import Odometry
                rclpy.init()
                node = Node("panel_ui")

                def odom_cb(m):
                    x = m.pose.pose.position.x
                    y = m.pose.pose.position.y
                    q = m.pose.pose.orientation
                    siny = 2 * (q.w * q.z + q.x * q.y)
                    cosy = 1 - 2 * (q.y * q.y + q.z * q.z)
                    self.robot = [x, y, math.atan2(siny, cosy)]

                node.create_subscription(Odometry, "/odom", odom_cb, 10)
                while rclpy.ok():
                    rclpy.spin_once(node, timeout_sec=0.05)
            except Exception as e:
                print("ROS:", e)

        threading.Thread(target=sh_worker, daemon=True).start()
        threading.Thread(target=ros_worker, daemon=True).start()


if __name__ == "__main__":
    Panel().mainloop()