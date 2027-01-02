# Shadow Puzzle

**Shadow Puzzle** là một tựa game giải đố không gian 3D được phát triển bằng **Unity 6** và **C#**, nơi người chơi sắp xếp và xoay các khối hình trên lưới 3D để tạo ra bóng chiếu lên tường khớp với hình mẫu yêu cầu.

> 🎮 **Chơi thử (Itch.io):** [[Link Itch.io](https://fasysd.itch.io/shadow-puzzle)]  
> 🎬 **Video Gameplay:** [[Link Video Gameplay](https://youtu.be/5h44YcUD8Dg)]  
> 📄 **Game Design Document (GDD):** [GDD - Ghép Bóng (Shadow Puzzle)](<docs/GDD - Ghép Bóng (Shadow Puzzle).md>)

![](image-1.png)
![](image.png)

## Tính năng chính

- **Cơ chế giải đố lưới 3D:** Đặt, xem trước (preview), xoay khối theo góc nhìn camera và thu hồi khối linh hoạt trên hệ tọa độ lưới 3D (`Vector3Int`).
- **Ràng buộc liên kết khối:** Các khối mới phải nối liền với khối khởi đầu; khi thu hồi một khối làm đứt liên kết, các khối bị tách rời sẽ tự động được thu hồi về túi đồ.
- **Undo / Redo đa bước:** Hỗ trợ hoàn tác và làm lại toàn bộ thao tác đặt, xoay, thu hồi (bao gồm cả khôi phục nguyên cụm khối bị thu hồi dây chuyền).
- **Hệ thống Dấu sáng (Collectibles):** Thu thập 3 loại dấu sáng ẩn (*Đèn lồng, Mặt trăng, Ngôi sao*) trong mỗi màn chơi.
- **6 màn chơi & Hướng dẫn tương tác:** Thiết kế 6 màn chơi tăng dần độ khó kèm hệ thống Tutorial từng bước ngay trong màn đầu tiên.
- **Lưu trữ tiến trình:** Tự động lưu trạng thái mở khóa màn chơi và kỷ lục Dấu sáng đã thu thập bằng JSON.

---

## Điều khiển

| Thao tác | Phím / Chuột |
| --- | --- |
| Xoay Camera quanh vùng chơi | Giữ **Chuột giữa** + Di chuyển chuột |
| Phóng to / Thu nhỏ Camera | **Cuộn chuột (Scroll)** |
| Chọn khối từ túi đồ / Chọn khối để chỉnh sửa / Đặt khối | **Chuột trái** |
| Xoay khối đang chọn (theo góc nhìn Camera) | **W / A / S / D** |
| Thu hồi khối đang chọn | **Backspace** |
| Hoàn tác (Undo) | **Mũi tên trái (`←`)** |
| Làm lại (Redo) | **Mũi tên phải (`→`)** |

---

## Kiến trúc

Dự án tập trung vào thiết kế kiến trúc gameplay sạch, dễ mở rộng và tách biệt giữa các hệ thống:

- **3D Grid System, BFS & Object Pooling (`PuzzleBlockManager`):**
  - Quản lý trạng thái các khối trên lưới 3D bằng `Dictionary<Vector3Int, PuzzleBlockController>`.
  - Sử dụng thuật toán **Breadth-First Search (BFS)** để duyệt đồ thị liên kết từ các khối gốc mỗi khi thu hồi khối, tự động phát hiện và thu hồi các cụm khối bị tách rời.
  - Áp dụng **Object Pooling** cho các hitbox vị trí đặt khối (`PlaceableBlockHitBox`) nhằm giảm tạo/hủy object trong runtime.
- **Finite State Machine (`PlayerStateMachine`):**
  - Tách biệt rõ các trạng thái điều khiển của người chơi: `Idle`, `PlacingBlock`, `EditingBlock` cùng `PlayerContext` dùng chung.
  - Kết hợp **Unity New Input System**, Raycast chọn khối/nút 3D và cơ chế khóa input an toàn trong lúc kiểm tra điều kiện thắng.
- **Command Pattern (`CommandHandleController`):**
  - Đóng gói các hành động gameplay thành các lệnh độc lập (`PlaceBlock_Command`, `RotateBlock_Command`, `RecallBlock_Command`) quản lý qua 2 stack lịch sử cho **Undo / Redo**.
  - Lưu snapshot dữ liệu cụm khối bị xóa (`PuzzleBlockData`) để Undo khôi phục lại chính xác vị trí và góc xoay.
- **Observer Pattern với ScriptableObject Event Channels (`Assets/_Scripts/SO/`):**
  - Tách biệt hoàn toàn logic gameplay khỏi UI túi đồ (`InventoryUIController`), UI vật phẩm thu thập, hệ thống âm thanh (`Audio/`), hướng dẫn chơi (`TutorialManager`) và luồng kiểm tra hoàn thành màn (`GameController`).
- **UI 2D/3D & Hệ thống lưu trữ:**
  - Kết hợp **uGUI** (Main Menu, Level Select, Inventory) với các nút bấm tương tác 3D bằng Raycast (`Button3DManager`, `Button3DController`).
  - Lưu/đọc tiến trình màn chơi và vật phẩm thu thập bằng `JsonUtility` + `PlayerPrefs` (`SaveManager`).

---

## 📂 Cấu trúc thư mục chính

```text
Assets/
├── Levels/                 # 6 scene màn chơi (Level1 -> Level6)
├── Scenes/                 # MainMenu & LevelMenu
└── _Scripts/
    ├── Audio/              # Quản lý nhạc nền và SFX
    ├── Command/            # Command Pattern (Place, Rotate, Recall, Undo/Redo)
    ├── PlayerState/        # State Machine điều khiển người chơi
    ├── SO/                 # ScriptableObject Event Channels & PuzzleBlockDataSO
    ├── UI/                 # Inventory UI, Level Select, 3D Buttons
    ├── GameController.cs   # Luồng kiểm tra điều kiện thắng & lưu dữ liệu màn
    ├── PuzzleBlockManager.cs # Quản lý lưới 3D, BFS & Object Pooling
    ├── SaveManager.cs      # Lưu / đọc tiến trình JSON
    └── TutorialManager.cs  # Hệ thống hướng dẫn tương tác theo sự kiện
```

---

## 🚀 Cách mở và chạy dự án

1. **Yêu cầu:** Unity `6000.6.12f1` (Unity 6) trở lên.
2. Clone repository:
   ```bash
   git clone <url-repo-cua-ban>
   ```
3. Mở dự án bằng **Unity Hub**.
4. Mở scene `Assets/Scenes/MainMenu.unity` và nhấn **Play**.
