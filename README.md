# VoidNightfall — 3D Base-Building Action Mech Shooter

> **Đồ án Tốt nghiệp Ngành Công nghệ Thông tin** — Khoa Công nghệ Thông tin, Trường Đại học Kiến trúc Đà Nẵng  
> **Sinh viên thực hiện:** Võ Huy Nghĩa (MSSV: 2251220237 — Lớp: 22CT5)  
> **Giảng viên hướng dẫn:** PGS.TS. Trần Mạnh Huy  

---

## 1. Giới thiệu tổng quan

**VoidNightfall** là trò chơi điện tử 3D góc nhìn từ trên xuống (**Top-Down**) được phát triển trên nền tảng **Unity Engine 6 (Universal Render Pipeline)**, kết hợp giữa hành động bắn súng tốc độ cao điều khiển chiến binh cơ giới (**Mecha**) và chiến thuật quy hoạch, xây dựng, quản lý hạ tầng căn cứ (**Base-Building & Power Grid Management**).

Người chơi phải khai thác tài nguyên hữu hạn, thiết lập mạng lưới truyền tải điện năng, xây dựng hệ thống phòng tuyến để bảo vệ **Command Center** qua **10 đợt tấn công (Wave)** của sinh vật ngoài hành tinh đồng thời chủ động tiêu diệt toàn bộ các ổ sinh quái trên bản đồ.

---

## 2. Điểm nhấn kỹ thuật & Kiến trúc hệ thống

* **Kiến trúc phân tầng 4 lớp kết hợp Event-Driven (`EventBus`):** Phân tách độc lập giữa *Presentation*, *Controller/Gameplay*, *Domain/Core Logic* và *Data Layer*. Toàn bộ payload sự kiện sử dụng kiểu tham trị `struct` (Zero-Allocation) kết hợp `Object Pooling` giúp triệt tiêu rác bộ nhớ (`Garbage Collection`), duy trì ổn định **68 – 75 FPS** ở độ phân giải Full HD ($1920 \times 1080$).
* **Thuật toán đồ thị mạng lưới điện (`BFS`) & Pin lưu trữ (`Energy Storage`):** Mô hình hóa mạng điện thành đồ thị vô hướng động $G = (V, E)$, tự động nối tia năng lượng (`LineRenderer`), duyệt lan truyền điện theo chiều rộng kích hoạt theo sự kiện và điều phối nạp/xả Pin dự trữ theo chu kỳ Tick.
* **Quy hoạch không gian đa ô trực quan (`Multi-Cell Grid Building`):** Hỗ trợ đặt công trình nhiều kích thước ($1\times1$, $2\times2$, $3\times3$, $7\times8$), hiển thị lưới ô cục bộ quanh con trỏ chuột (`PlacementGridVisualizer`), bóng mờ bán trong suốt, di chuyển, hoàn trả $50\%$ tài nguyên khi bán và sửa chữa vùng chọn bằng Drone nano (`RepairDrone`).
* **Động học nhân vật cơ giới (`Mecha Kinematics`):** Phân tách góc xoay nửa thân dưới theo vector di chuyển vật lý (`FixedUpdate`) và ghi đè góc xoay nửa thân trên $360^\circ$ ngắm bắn theo chuột sau giai đoạn hoạt ảnh (`LateUpdate`), tích hợp kỹ năng lướt `Dash` (I-Frames + Ghost Trail) và triệu hồi Drone khai thác tự động (`Q`).
* **Tự động hóa dựng tài sản 3D (`Procedural 3D Asset Generation`):** Sử dụng kịch bản Python (`bpy`) trên **Blender 5.1.2** để tự động hóa quy trình dựng lưới, gán vật liệu PBR/Emission và chuẩn hóa tọa độ xuất sang Unity 6 URP.

---

## 3. Cấu trúc tổ chức dự án

```text
VoidNightfall/
├── Assets/
│   ├── _Project/                 # Toàn bộ mã nguồn và tài nguyên tự phát triển
│   │   ├── Animations/           # Animator Controller, Blend Tree cho Mecha & Enemy
│   │   ├── Audio/                # Hiệu ứng âm thanh (SFX) chiến đấu, xây dựng
│   │   ├── Materials/            # Vật liệu URP Lit, Hologram, M_DashGhost
│   │   ├── Models/               # Mô hình 3D công trình xuất từ Blender (.fbx)
│   │   ├── Prefabs/              # Prefab Công trình, Drone, Kẻ địch, UI
│   │   ├── Scenes/               # Màn chơi chính (SampleScene.unity)
│   │   ├── ScriptableObjects/    # Dữ liệu cân bằng BuildingData (14) & EnemyData (4)
│   │   ├── Scripts/              # Mã nguồn C# phân chia theo 9 module chức năng
│   │   ├── Terrain_Layer/        # Dữ liệu địa hình và lớp phủ PBR
│   │   └── Textures/             # Texture bề mặt và bộ icon RiftResourceHUD
│   └── ThirdParty/               # Các gói tài nguyên mở từ Unity Asset Store
├── Docs/                         # Tài liệu thiết kế, sơ đồ kiến trúc và ảnh minh họa
├── Tools/
│   └── BlenderScripts/           # Kịch bản Python (bpy) dựng tự động mô hình 3D
├── Packages/                     # Quản lý gói thư viện Unity 6 (URP, Input System, AI Nav)
└── ProjectSettings/              # Cấu hình vật lý, Layer Matrix và chất lượng đồ họa