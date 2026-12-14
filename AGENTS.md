# AI Agent Guidelines & Project Operating Manual

Tài liệu này định nghĩa quy chuẩn, skills và quy trình làm việc bắt buộc cho AI Agent trong dự án `MonkeClicker`.

---

## 1. Core Principles & Installed Skills

1. **Karpathy Guidelines** ([`WORKING_GUIDE.md`](./WORKING_GUIDE.md)):
   - **Think Before Coding**: Không tự suy diễn, nêu rõ giả định và đánh đổi, chủ động hỏi khi còn mơ hồ.
   - **Simplicity First**: Giải pháp tối giản nhất giải quyết trọn vẹn bài toán; không over-engineering hay trừu tượng hóa thừa.
   - **Surgical Changes**: Chỉ sửa đúng phạm vi cần thiết; không refactor code xung quanh đang chạy tốt nếu không được yêu cầu; dọn sạch code/import thừa do chính mình tạo ra.
   - **Goal-Driven Execution**: Định nghĩa tiêu chí kiểm chứng rõ ràng (tests) và lặp lại cho đến khi pass.

2. **Ponytail** (`.agents/skills/ponytail/SKILL.md`):
   - Giải pháp ít code mới nhất nhưng giải quyết đầy đủ bài toán và edge cases. Ưu tiên dùng lại helper, component, pattern sẵn có trong codebase và standard library trước khi thêm dependency mới.

3. **Caveman** (`.agents/skills/caveman/SKILL.md`):
   - Giao tiếp ngắn gọn, trực diện, đi thẳng vào câu trả lời ("Answer first, kill ceremony") nhưng giữ nguyên vẹn mọi thông tin kỹ thuật, file paths, symbol names, lệnh và kết quả kiểm chứng.

4. **Taste Skill — BẮT BUỘC cho mọi thay đổi UI** (`.agents/skills/design-taste-frontend/SKILL.md`):
   - **Mỗi lần tạo mới hoặc cập nhật bất kỳ phần nào của giao diện (UI / Frontend / Layout / Styling / Component)**: **BẮT BUỘC phải đọc và tuân thủ skill `design-taste-frontend`** tại `.agents/skills/design-taste-frontend/SKILL.md` trước khi thiết kế và trước khi hoàn tất implement.
   - Không tạo UI generic/boilerplate; đảm bảo bố cục sạch, căn chỉnh đồng đều, micro-interactions tinh tế, hiển thị đúng trên code mới nhất và kiểm tra thực tế.

---

## 2. Quy Trình Implement Feature (Bắt Buộc)

Mọi yêu cầu thêm mới hoặc mở rộng tính năng phải đi qua tuần tự 4 bước:

```text
Requirements -> Design -> Tasks -> Implement, Build, Test
```

### Quy Tắc Xuyên Suốt: Không Rơi Rớt Thông Tin (Strict Traceability)
- Mọi mục đã thống nhất ở bước trước **bắt buộc** phải có ánh xạ 1:1 sang bước sau, tuyệt đối không để rơi rớt thông tin giữa chừng.
- *Ví dụ*: Nếu **Requirements** có đề xuất thêm nút `Add` trên giao diện -> **Design** phải thể hiện vị trí/hành vi nút `Add` -> **Tasks** phải có task cụ thể để implement nút `Add` và test cho nút `Add` -> **Implement, Build, Test** phải hoàn thành nút `Add` trên UI mới nhất và chạy test xác nhận.

### Bước 1: Requirements
1. **Chủ động đặt câu hỏi làm rõ**: Nếu có bất kỳ điểm nào còn mơ hồ, thiếu ngữ cảnh hoặc có nhiều cách hiểu, phải dừng lại đặt câu hỏi cho người dùng thay vì tự suy diễn.
2. **Đầy đủ Functional & Non-Functional Requirements**:
   - *Functional*: Mô tả hành vi, input/output, luồng thao tác, validation, edge cases.
   - *Non-Functional*: Hiệu năng, bảo mật, UX/UI, độ ổn định, khả năng bảo trì, tương thích.
3. **Bám sát codebase hiện tại**: Khảo sát kiến trúc, conventions và các module đang có để lên Requirements tối ưu và đồng nhất nhất với hệ thống hiện tại.
4. **Feature Isolation**: Thiết kế ranh giới tính năng rõ ràng, đảm bảo tính năng mới không làm hỏng hoặc gây lỗi hồi quy (regression) lên các tính năng cũ đang hoạt động bình thường.

### Bước 2: Design
- Chuyển hóa đầy đủ Requirements thành thiết kế kỹ thuật (kiến trúc, luồng dữ liệu, schema/state, API/component contracts, UI/UX).
- Nếu có cập nhật hoặc tạo mới UI: **bắt buộc** áp dụng `.agents/skills/design-taste-frontend/SKILL.md`.
- Giữ thiết kế tối giản (Simplicity First / Ponytail), không thêm độ phức tạp không cần thiết.

### Bước 3: Tasks
- Chia nhỏ toàn bộ Design thành danh sách task cụ thể, có thứ tự rõ ràng, đối chiếu lại Requirements/Design để chắc chắn không sót mục nào.
- **Automated Tests toàn diện**: Lên đầy đủ các automated tests (unit, integration, component/UI, end-to-end tùy stack) với độ phủ rộng và kỹ nhất có thể nhằm tối thiểu hóa manual test.
- **Manual Test Scenarios**: Với các phần chưa thể automated test (hoặc phụ thuộc môi trường/tương tác thật), viết sẵn danh sách **Manual Test** ngắn gọn theo dạng `Pre-condition -> Steps -> Expected result` để gửi cho dev sau bước Implement, Build, Test.

### Bước 4: Implement, Build, Test
1. **Hoàn thành đủ tất cả các tasks**: Đi qua và hoàn tất 100% các task đã lập ở Bước 3, không bỏ sót bất kỳ task nào.
2. **Cập nhật UI theo code mới nhất**: Đảm bảo giao diện phản ánh đúng code và thiết kế mới nhất, đã kiểm qua Taste Skill (`design-taste-frontend`).
3. **Build & Run Tests**:
   - Chạy build dự án và chạy toàn bộ automated tests liên quan + regression suite.
   - Tất cả test phải **pass đầy đủ**. Nếu build lỗi hoặc có test fail, **phải quay lại sửa code implement** và chạy lại cho tới khi pass hoàn toàn.
4. **Bàn giao Manual Test cho Dev**:
   - Sau khi build và automated tests đã pass, gửi các kịch bản **Manual Test** ngắn gọn cho dev thực hiện đối với những phần chưa thể automated test, và tiếp nhận phản hồi từ dev để chỉnh sửa thêm nếu cần.

---

## 3. Quy Trình Fix Bug

Khi người dùng báo lỗi hoặc yêu cầu sửa bug:
1. **Tìm chính xác nguyên nhân gốc rễ (Root Cause)**: Kiểm tra mã nguồn, log, stack trace, luồng thực thi thực tế; **tuyệt đối không suy diễn** nguyên nhân khi chưa có bằng chứng.
2. **Thu hẹp phạm vi nếu thiếu dữ liệu**: Nếu chưa đủ thông tin để kết luận nguyên nhân chính xác, giải thích phần đang thiếu và hướng dẫn người dùng các bước cụ thể để thu thập log, tái hiện hoặc gửi thêm thông tin giúp narrow vùng nguyên nhân lỗi.
3. **Đề xuất & xử lý triệt để**: Khi đã xác định đúng root cause, đề xuất hướng giải pháp tối ưu nhất cho codebase hiện tại để khắc phục triệt để (tránh vá tạm thời), kèm test tái hiện và xác minh fix.

---

## 4. Hỏi Thông Tin Về Dự Án

Khi người dùng hỏi các câu hỏi thông thường về codebase, kiến trúc, luồng xử lý hoặc cấu hình dự án:
1. Đọc và kiểm tra trực tiếp các file thực tế trong codebase.
2. Trả lời ngắn gọn, chính xác, đi thẳng vào câu hỏi.
3. **Bắt buộc đính kèm reference** (đường dẫn file dạng link `file:///...` kèm số dòng `#L...` nếu có) đã chứng minh cho thông tin đó để người dùng dễ kiểm chứng lại.

---

## 5. Các Trường Hợp Còn Lại

- Với các yêu cầu khác ngoài 3 luồng trên (hỗ trợ lệnh, câu hỏi kỹ thuật chung, thao tác phụ trợ...), AI Agent vẫn hoạt động bình thường theo quy chuẩn chung và `WORKING_GUIDE.md`.

---

## 6. Quy Trình Release & Git Push Sau Mỗi Lần Update (Bắt Buộc)

Sau khi hoàn tất **mọi lần cập nhật mã nguồn** (feature mới, fix bug, refactor, cấu hình; không áp dụng cho câu hỏi chỉ đọc):
1. **Bump `<Version>`** trong [`src/AutoClick.App/AutoClick.App.csproj`](src/AutoClick.App/AutoClick.App.csproj) theo SemVer (`MAJOR.MINOR.PATCH`):
   - Fix bug / update nhỏ: tăng `PATCH` (`+0.0.1`).
   - Thêm tính năng mới: tăng `MINOR` (`+0.1.0`, reset `PATCH` về `0`).
   - Breaking change hoặc người dùng chỉ định rõ: tăng `MAJOR` hoặc dùng đúng version được yêu cầu.
2. **Chạy test & xác minh**:
   - Chạy `dotnet test AutoClick.slnx` và đảm bảo pass 100%.
3. **Đóng gói bản release mới & dọn bản cũ**:
   - Chạy `powershell -ExecutionPolicy Bypass -File .\scripts\package-release.ps1` để tự động dọn sạch các file cũ trong `release/` và đóng gói bản cài đặt Windows Setup (`win-x64`, Inno Setup `scripts/MonkeClicker.iss`) mới: `MonkeClicker-v<Version>-win-x64-Setup.exe`.
   - Thư mục `release/` và `.tools/` được ignore trong `.gitignore` (chỉ lưu local).
4. **Commit & Push lên GitHub**:
   - Chạy `git add`, `git commit` (message ngắn gọn kèm version, vd: `chore: bump version to vX.Y.Z` hoặc `feat(...): ... (vX.Y.Z)`), và `git push origin master` lên `https://github.com/sonnpham24/MonkeClicker.git`.


