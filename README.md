# VoidNightfall — 3D Base-Building Action Mech Shooter

![Unity](https://img.shields.io/badge/Unity-6000.4.1f1_(URP)-000000?style=flat-square&logo=unity)
![C#](https://img.shields.io/badge/Language-C%23_12-239120?style=flat-square&logo=csharp)
![Blender](https://img.shields.io/badge/3D_Automation-Blender_5.1.2_(bpy)-F5792A?style=flat-square&logo=blender)
![Platform](https://img.shields.io/badge/Platform-Windows_PC-0078D6?style=flat-square&logo=windows)
![Release](https://img.shields.io/badge/Thesis_Release-v1.0.0--thesis-blue?style=flat-square)

> **Đồ án Tốt nghiệp Ngành Công nghệ Thông tin** — Khoa Công nghệ Thông tin, Trường Đại học Kiến trúc Đà Nẵng  
> **Sinh viên thực hiện:** Võ Huy Nghĩa (MSSV: 2251220237 — Lớp: 22CT5)  
> **Giảng viên hướng dẫn:** PGS.TS. Trần Mạnh Huy  

---

## 1. Giới thiệu tổng quan & Luật chơi cốt lõi

**VoidNightfall** là trò chơi điện tử 3D góc nhìn từ trên xuống (**Top-Down**) được phát triển trên nền tảng **Unity Engine 6 (Universal Render Pipeline)**, kết hợp giữa hành động bắn súng tốc độ cao điều khiển chiến binh cơ giới (**Mecha**) và chiến thuật quy hoạch, xây dựng, quản lý hạ tầng căn cứ (**Base-Building & Power Grid Management**).

* **Điều kiện chiến thắng (Victory):** Bảo vệ an toàn công trình trung tâm (`MainBase_CommandCenter`) qua **10 đợt tấn công (Wave)** của sinh vật ngoài hành tinh (chu kỳ 5 phút / 4 phút / 3 phút tùy độ khó) và chủ động tiêu diệt toàn bộ các **Ổ sinh quái (Enemy Spawners)** trên bản đồ.
* **Điều kiện thất bại (Defeat):** Nhà chính (`MainBase_CommandCenter`) bị kẻ địch phá hủy hoàn toàn ($\text{HP} \le 0$).

---

## 2. Điểm nhấn kỹ thuật & Kiến trúc hệ thống

* **Kiến trúc phân tầng 4 lớp kết hợp Event-Driven (`EventBus`):** Phân tách độc lập giữa *Presentation*, *Controller/Gameplay*, *Domain/Core Logic* và *Data Layer*. Toàn bộ payload sự kiện sử dụng kiểu tham trị `struct` (**Zero-Allocation**) kết hợp **Object Pooling** giúp triệt tiêu rác bộ nhớ (`Garbage Collection`) trong vòng lặp khung hình.
* **Thuật toán đồ thị mạng lưới điện (`BFS`) & Pin lưu trữ (`Energy Storage`):** Mô hình hóa mạng điện thành đồ thị vô hướng động $G = (V, E)$, tự động nối tia năng lượng (`LineRenderer`), duyệt lan truyền điện theo chiều rộng kích hoạt theo sự kiện và điều phối nạp/xả Pin dự trữ theo chu kỳ Tick $1.0\text{s}$.
* **Quy hoạch không gian đa ô trực quan (`Multi-Cell Grid Building`):** Hỗ trợ đặt công trình nhiều kích thước ($1\times1$, $2\times2$, $3\times3$, $7\times8$), hiển thị lưới ô cục bộ quanh con trỏ chuột (`PlacementGridVisualizer`), bóng mờ bán trong suốt, di chuyển (`Move`), hoàn trả $50\%$ tài nguyên khi bán (`Sell`) và sửa chữa vùng chọn ($3\times3$ đến $9\times9$) bằng Drone nano (`RepairDrone`).
* **Động học nhân vật cơ giới (`Mecha Kinematics`):** Phân tách góc xoay nửa thân dưới theo vector di chuyển vật lý (`FixedUpdate`) và ghi đè góc xoay nửa thân trên $360^\circ$ ngắm bắn theo chuột sau giai đoạn hoạt ảnh (`LateUpdate`), tích hợp kỹ năng lướt `Dash` (`I-Frames` + `DashGhostTrail`) và triệu hồi Drone khai thác tự động (`Q`).
* **Tự động hóa dựng tài sản 3D (`Procedural 3D Asset Generation`):** Sử dụng kịch bản Python (`bpy`) trên **Blender 5.1.2** để tự động hóa quy trình dựng lưới, gán vật liệu PBR/Emission và chuẩn hóa tọa độ xuất sang Unity 6 URP cho bộ 14 công trình.

### Kiến trúc phân tầng & Thiết kế tài sản 3D

| Kiến trúc phần mềm 4 lớp & EventBus | Thiết kế kỹ thuật & Tự động hóa Blender (`bpy`) |
| :---: | :---: |
| ![Kiến trúc 4 lớp](Docs/Images/DATN-SoDoKienTrucPhanTang4lop.drawio.png) | ![Thiết kế công trình Solar Panel](Docs/Images/BanThietKe_Solarpanel.png) |

---

## 3. Hệ thống thực thể trong trò chơi (Data-Driven)

Toàn bộ thông số cân bằng được tách rời khỏi mã nguồn C# thông qua `ScriptableObject` (`BuildingData` và `EnemyData`):

* **14 Công trình thuộc 5 phân nhóm:**
  * *MainBase:* `Command Center` ($7\times8$).
  * *Energy:* `Wind Turbine`, `Solar Panel`, `Carbonium Power Gen`, `Energy Node`, `Energy Storage`.
  * *Resource:* `Carbonium Extractor`, `Metal Extractor`, `Carbonium Storage`, `Metal Storage`.
  * *Defense:* `Defense Wall`, `Short-Range Turret`, `Long-Range Turret (Rocket)`, `Flamethrower Turret`.
  * *Repair:* `Repair Drone` (triệu hồi quét vùng sửa chữa).
* **4 Chủng loại AI kẻ địch (NavMesh + FSM):**
  * `Void Swarmer` (`ED_Weakest`): Trinh sát tốc độ cao, bỏ chạy (`Fleeing`) khi máu $< 20\%$ nếu không có thủ lĩnh gần đó.
  * `Void Stalker` (`ED_Basic`): Lực lượng cận chiến nòng cốt phá tường và công trình.
  * `Acid Spitter` (`ED_Ranged`): Tấn công tầm xa ($12\text{m}$), xuất hiện từ Wave 3.
  * `Void Ravager` (`ED_Leader`): Thủ lĩnh giáp nặng xuất hiện từ Wave 5, sở hữu hào quang tăng $+20\%$ tốc độ di chuyển cho đồng minh trong bán kính $10\text{m}$.

---

## 4. Kết quả kiểm thử & Hiệu năng (Unity Profiler)

Hệ thống được kiểm thử trên 12 kịch bản chức năng (`TC01` – `TC12`) và đo đạc hiệu năng thực tế trong kịch bản tải nặng (**$55+$ kẻ địch**, **$35+$ công trình**, **$1.200+$ bụi cỏ PBR** ở độ phân giải Full HD $1920 \times 1080$):

| Tiêu chí đánh giá | Ngưỡng mục tiêu (`NFR`) | Kết quả đo thực tế | Trạng thái |
| :--- | :--- | :--- | :--- |
| **Tốc độ khung hình (FPS)** | $\ge 60\text{ FPS}$ | **$68 - 75\text{ FPS}$** | Đạt chuẩn |
| **Thời gian xử lý khung hình (Main Thread)** | $< 16.6\text{ ms}$ | **$11.2 - 14.5\text{ ms}$** | Đạt chuẩn |
| **Bộ nhớ RAM / VRAM tiêu thụ** | $< 2.5\text{ GB}$ / $< 2.0\text{ GB}$ | **$1.65\text{ GB}$ RAM / $1.15\text{ GB}$ VRAM** | Đạt chuẩn |
| **Kiểm thử chức năng (Test Cases)** | $12/12$ kịch bản cốt lõi | **$12/12\text{ Pass}$ ($100\%$)** | Hoàn thành |

---

## 5. Cấu trúc tổ chức dự án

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
    │   └── Images/                   # Ảnh sơ đồ UML & Concept thiết kế
    ├── Tools/
    │   └── BlenderScripts/           # Kịch bản Python (bpy) dựng tự động mô hình 3D
    ├── Packages/                     # Quản lý gói thư viện Unity 6 (URP, Input System, AI Nav)
    └── ProjectSettings/              # Cấu hình vật lý, Layer Matrix và chất lượng đồ họa

---

## 6. Công nghệ sử dụng

| Thành phần | Phiên bản / Công cụ |
| :--- | :--- |
| **Game Engine** | Unity 6 (`6000.4.1f1`) — Universal Render Pipeline (`URP 17.x`) |
| **Ngôn ngữ lập trình** | C# (`.NET Standard 2.1`) & Python 3 (`Blender bpy API`) |
| **Công cụ đồ họa 3D** | Blender `5.1.2`, Adobe Photoshop |
| **IDE & Quản lý mã nguồn** | Visual Studio 2022 / VS Code, Git & GitHub |

---

## 7. Hướng dẫn cài đặt và chạy dự án

1. Cài đặt **Unity Hub** và phiên bản **Unity Editor `6000.4.1f1`** (kèm module *Windows Build Support*).
2. Clone kho lưu trữ về máy cục bộ:

       git clone https://github.com/vohuynghia/VoidNightfall.git

3. Mở **Unity Hub** $\rightarrow$ chọn **Add > Add project from disk** $\rightarrow$ trỏ đến thư mục `VoidNightfall`.
4. Trong cửa sổ **Project**, mở màn chơi `Assets/_Project/Scenes/SampleScene.unity` và nhấn **Play (`Ctrl + P`)**.

### Phím tắt điều khiển chính
* **`W, A, S, D`:** Di chuyển nhân vật Mecha.
* **`Chuột trái` / `Chuột phải`:** Bắn tầm xa (hoặc xác nhận đặt/sửa/bán công trình) / Đánh cận chiến (hoặc hủy thao tác).
* **`Space`:** Kỹ năng lướt nhanh (`Dash`) kèm bất tử tạm thời (`I-Frames`).
* **`Q`:** Triệu hồi Drone khai thác tự động tại vỉa quặng gần con trỏ chuột.
* **`Lăn chuột`:** Thay đổi kích thước vùng quét sửa chữa (`Repair Mode`).

---

## 8. Ghi nhận bản quyền tài nguyên (Asset Provenance)

* **Mã nguồn, kiến trúc hệ thống, giao diện UI và mô hình 3D 14 công trình:** Sinh viên tự thiết kế và lập trình $100\%$.
* **Tài nguyên mở sử dụng theo giấy phép *Standard Unity Asset Store EULA*:** `MediumMechStriker` (khung xương Mecha), `Blue Olive Studio — Crystals set` (vỉa khoáng sản), `Trees_WorldSpace_FREE` & `3D_Game_Assets_Flora` (thảm thực vật môi trường).