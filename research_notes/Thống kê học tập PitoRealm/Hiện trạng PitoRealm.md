# Hiện trạng PitoRealm

## Bảng Study hiện trả lời được gì?

### Kết luận

**Progress** đã cho biết tổng thời lượng theo môn trong tuần lịch và có biểu đồ cột từng ngày. Phần có thể nâng cấp ngay là chọn kỳ, đọc tỷ trọng, so sánh và mở các phiên đứng sau một con số.

### Đối chiếu mã nguồn

- **Study** có Today, Timer, Plan, Progress và History. Today hiện tổng thời lượng, số đầu việc hoàn thành, tiến độ mục tiêu tuần và streak. Plan quản lý môn, việc, hạn và mục tiêu thời lượng. Timer có đếm ngược 1–720 phút, bấm giờ tự do, chọn môn/việc, Focus Guard, nghỉ cố định hoặc tích lũy, lưu sớm và bỏ phiên. [StudyBoard.xaml](../../src/PitoRealm.Desktop/Panel/StudyBoard.xaml#L69), [StudyBoard.xaml.cs](../../src/PitoRealm.Desktop/Panel/StudyBoard.xaml.cs#L117), [README.md](../../README.md#L83)
- **Progress** dùng dữ liệu từ thứ Hai tới hôm nay, hiển thị 7 cột của cả tuần, danh sách môn sắp theo thời lượng với phút/giờ và mốc streak. Cột các ngày tiếp theo bằng 0. Giao diện phần thời lượng hiện gồm mục tiêu tuần và các hàng tên môn kèm thời lượng. [StudyTracking.cs](../../src/PitoRealm.Core/StudyTracking.cs#L182), [StudyJournal.cs](../../src/PitoRealm.Core/StudyJournal.cs#L114), [StudyBoard.xaml.cs](../../src/PitoRealm.Desktop/Panel/StudyBoard.xaml.cs#L203)
- **History** có phân trang theo cặp `day, rowid`, hiện ngày, nguồn, môn, đầu việc, thời lượng, ghi chú và tóm tắt timer khi có. Hộp thoại thêm tay nhận ngày/phút, hộp thoại sửa phiên nhận môn/việc/ghi chú. [StudyJournal.cs](../../src/PitoRealm.Core/StudyJournal.cs#L83), [StudyBoard.xaml.cs](../../src/PitoRealm.Desktop/Panel/StudyBoard.xaml.cs#L294), [StudyBoard.xaml.cs](../../src/PitoRealm.Desktop/Panel/StudyBoard.xaml.cs#L385)

### Suy luận cho sản phẩm

- Đặt câu hỏi “Mình dành thời gian cho môn nào?” trong Progress. Ba lựa chọn đề xuất là **Hôm nay**, **7 ngày gần nhất** và **Tuần này**. Kỳ đầu dùng ngày địa phương, kỳ thứ hai gồm hôm nay và 6 ngày trước, kỳ thứ ba theo tuần lịch của mục tiêu hiện tại. Hiện ngày bắt đầu và kết thúc của khoảng để người dùng dễ đọc.
- Dữ liệu theo ngày hỗ trợ cột ngày, tổng theo môn và việc, phần trăm, số phiên đã ghi, so sánh kỳ, lịch nhiệt theo ngày và lọc để xem lại phiên. Mục tiêu 150 phút mặc định là mục tiêu tuần toàn bộ việc học. Đặt mục tiêu tuần riêng từng môn cần mở rộng mô hình.

### Phạm vi kiểm tra

- Đối chiếu mã nguồn và các kịch bản kiểm thử hiện có. Các hành vi nêu trên được xác minh qua luồng WPF và lõi, chưa mở giao diện chạy thật trong lần khảo sát này.

## Dữ liệu nào có thể dùng cho thống kê?

### Kết luận

Có thể dựng báo cáo theo kỳ từ dữ liệu SQLite hiện có. Phần lớn chỉ cần mở rộng truy vấn đọc và giao diện. Dữ liệu phiên đủ chi tiết để đổi cách trình bày mà giữ được cả lịch sử đã lưu.

### Đối chiếu mã nguồn

- `study_session` lưu ID, ngày địa phương `yyyy-MM-dd`, thời lượng thực học theo mili giây, mã môn và việc có thể rỗng, ghi chú, nguồn, cờ xét streak và `day_elapsed_ms` tùy chọn. Có index theo ngày và theo task. `study_timer_summary` có thể lưu mục tiêu đếm ngược, thời lượng nghỉ, số dư nghỉ, tiền thưởng. `StudyEntry` đưa ra ngày và thời lượng, danh mục, nguồn, ghi chú và tóm tắt. [SqliteStore.cs](../../src/PitoRealm.Core/SqliteStore.cs#L77), [SqliteStore.cs](../../src/PitoRealm.Core/SqliteStore.cs#L167), [StudyJournal.cs](../../src/PitoRealm.Core/StudyJournal.cs#L35), [StudyTracking.cs](../../src/PitoRealm.Core/StudyTracking.cs#L12)
- `Timer` là phiên đã lưu hoặc tự hoàn tất có ít nhất 1 ms học. `Manual` là buổi tự nhập ngày và số phút từ 1–1.440, có thể nhập bù. `Imported` được dựng từ `focus_completed` cũ, bắt đầu ở nhóm chưa phân loại. Buổi nhập bù và phiên đã nhập từ lịch sử có mặt trong tổng thời lượng nhưng không xét thưởng streak. Phiên bị bỏ hoặc gián đoạn chỉ đi vào nhật ký sự kiện của thành phố. [StudyTracking.cs](../../src/PitoRealm.Core/StudyTracking.cs#L133), [StudyTracking.cs](../../src/PitoRealm.Core/StudyTracking.cs#L260), [StudyJournal.cs](../../src/PitoRealm.Core/StudyJournal.cs#L11), [CityCommands.cs](../../src/PitoRealm.Core/CityCommands.cs#L142), [PitoRealmEngine.cs](../../src/PitoRealm.Core/PitoRealmEngine.cs#L48)
- `study_day_totals` giữ tổng hiển thị cho Mini/Flame và tổng xét streak. `study_task_day` giữ tổng theo việc và ngày. Trigger xử lý chuyển mã việc, còn tỷ trọng môn hiện có thể đọc trực tiếp `study_session` sau mọi chỉnh sửa. Đổi tên môn giữ ID, sửa phiên đổi mã môn/việc/ghi chú và tăng revision. Chuyển môn của một đầu việc cập nhật danh mục, phiên cũ chỉ đổi môn nếu người dùng gắn lại phiên. Cột `subject_id` trên bản ghi là nguồn gán theo môn để tổng hợp. [SqliteStore.cs](../../src/PitoRealm.Core/SqliteStore.cs#L117), [StudyTracking.cs](../../src/PitoRealm.Core/StudyTracking.cs#L201), [StudyTracking.cs](../../src/PitoRealm.Core/StudyTracking.cs#L275), [StudyTracking.cs](../../src/PitoRealm.Core/StudyTracking.cs#L356), [StudyJournal.cs](../../src/PitoRealm.Core/StudyJournal.cs#L71)
- `StudyBoard.Refresh` gọi `GameService.StudyDashboardAsync` rồi `PitoRealmEngine.GetStudyDashboard`. Board nạp lại khi revision hoặc ngày địa phương đổi. `StudyJournal.WeekTotals` đã `GROUP BY day, subject_id`, giữ ms trong SQL rồi chia lấy phần nguyên lúc tạo DTO phút. `GetStudyHistory` dùng cursor và giao dịch SQLite, hiện tìm toàn bộ lịch sử. [StudyBoard.xaml.cs](../../src/PitoRealm.Desktop/Panel/StudyBoard.xaml.cs#L60), [GameService.cs](../../src/PitoRealm.Desktop/GameService.cs#L200), [PitoRealmEngine.cs](../../src/PitoRealm.Core/PitoRealmEngine.cs#L220), [StudyJournal.cs](../../src/PitoRealm.Core/StudyJournal.cs#L114)

### Suy luận cho triển khai

- Mở rộng cách truy vấn `WeekTotals` thành tổng theo khoảng ngày, giữ ms xuyên suốt tới khi định dạng. Tính `% = ms của môn / tổng ms trong phạm vi đang xem × 100`, gồm nhóm **Uncategorized**, trình bày rõ khi chưa có dữ liệu. Chẳng hạn 45 giây mỗi môn vẫn là 50/50, dù `StudySubjectTime.Minutes` hiện trả 0 cho từng môn. Cột từng ngày, tỷ trọng và danh sách phiên dùng cùng phạm vi và nguồn. Mặc định dùng cả ba nguồn, xem riêng Timer/Manual/Imported khi cần.
- Truy vấn phân trang của History có thể nhận khoảng ngày, mã môn hoặc điều kiện `IS NULL` cho nhóm chưa phân loại. Giữ thứ tự `(day, rowid)` và sửa phiên bằng luồng có sẵn. Nhấn vào môn hoặc ngày phải mở toàn bộ phiên khớp điều kiện, kể cả khi vượt trang đầu. Tính số liệu ngay từ SQLite.
- So sánh **7 ngày gần nhất** với 7 ngày liền trước, hiện chênh lệch thời lượng và điểm phần trăm theo môn. Hôm nay là ngày đang diễn ra. Nếu kỳ trước có 0 ms thì hiển thị chênh lệch thời lượng và bỏ tỷ lệ tăng trưởng. Các ngày trống vẫn góp vào mẫu số của chỉ số “trung bình mỗi ngày”.

### Khoảng trống dữ liệu

- Mô hình có một môn/một đầu việc trên mỗi phiên và ghi chú văn bản. Tag nhiều giá trị, mục tiêu riêng theo môn và lịch sử thay đổi mục tiêu cần thêm dữ liệu nếu đưa vào các bản sau. [StudyTracking.cs](../../src/PitoRealm.Core/StudyTracking.cs#L12), [StudyTracking.cs](../../src/PitoRealm.Core/StudyTracking.cs#L111)

## Cần xử lý mốc thời gian thế nào?

### Kết luận

Báo cáo ngày nên dùng quy ước ngày đã ghi của Study để các tổng đối chiếu được với History. Biểu đồ phân bổ chính xác theo giờ hoặc theo đoạn học liên tục là một yêu cầu dữ liệu khác.

### Đối chiếu mã nguồn

- Timer gán cả phiên cho ngày địa phương lúc kết thúc trong History, Progress và streak. Mini/Flame dùng phần sau nửa đêm và cộng phần đã học của phiên đang chạy trên snapshot. Ví dụ test: phiên 40 phút bắt đầu 23:30 xuất hiện ngày kế và cộng cả 40 phút cho streak; một phiên khác học 86 phút qua nửa đêm chỉ cộng 45 phút cho Flame của ngày mới. [StudyTracking.cs](../../src/PitoRealm.Core/StudyTracking.cs#L72), [StudyTracking.cs](../../src/PitoRealm.Core/StudyTracking.cs#L133), [PitoRealmEngine.cs](../../src/PitoRealm.Core/PitoRealmEngine.cs#L82), [StudyStreakRewards](../../tests/PitoRealm.Scenarios/Program.cs#L777), [StudyTimerDailyProgress](../../tests/PitoRealm.Scenarios/Program.cs#L854)
- Elapsed timer đã trừ thời gian nghỉ, chờ resume và thời gian bị Focus Guard chặn. Tóm tắt timer lưu tổng nghỉ, nhật ký sự kiện timer có `StartedAt`/`EndedAt`, tuy nhiên dữ liệu không chứa chuỗi khoảng nghỉ/guard hay thời lượng học mỗi giờ đã lưu. Buổi nhập tay có ngày và thời lượng. [State.cs](../../src/PitoRealm.Core/State.cs#L143), [State.cs](../../src/PitoRealm.Core/State.cs#L164), [CityCommands.cs](../../src/PitoRealm.Core/CityCommands.cs#L156), [StudyTracking.cs](../../src/PitoRealm.Core/StudyTracking.cs#L260)

### Suy luận cho triển khai

- Ví dụ tài liệu quy tắc cho bản đầu. Phiên Toán 23:30–00:10 có 40 phút thực học thì History, bảng tỷ trọng ngày và cột của ngày kết thúc đều tính 40 phút. Analytics tính khi phiên đã ghi, ngay cả khi phần Flame thay đổi mỗi giây. Cách gán này giữ các phiên cũ và buổi nhập tay đọc được nhất quán.
- Có thể thêm danh sách **phiên bắt đầu lúc nào** bằng nhật ký timer khi có cặp timestamp, với các bản ghi nhập tay hiển thị ngày. Nếu cần heatmap **phút thực học theo giờ** hoặc chia ngày theo thời điểm thực học, bản mới phải lưu các đoạn hoạt động hoặc các phần thời lượng theo bucket tại lúc timer chạy. Chỉ dùng giờ bắt đầu/kết thúc để đổ phút vào từng giờ sẽ đưa thời gian nghỉ hoặc Guard vào biểu đồ.
- Kiểm tra khi triển khai bằng các ca phiên dưới một phút, phiên qua đêm, `Uncategorized`, sửa môn thay đổi cả bảng và lịch sử lọc, nhập bù có ở tổng nhưng tách khỏi streak, ngày rỗng và phiên bỏ/gián đoạn. Repo đã có ca migration/reassign, phân trang, qua nửa đêm và Study Timer. [Kịch bản Study](../../tests/PitoRealm.Scenarios/Program.cs#L15)

### Khoảng trống dữ liệu

- Mẫu heatmap theo giờ sẽ thiếu dữ liệu chính xác cho một phần lịch sử cũ. Timestamp hiện có phù hợp với câu hỏi về giờ bắt đầu hoặc khoảng phiên, còn phép phân bổ chính xác theo khung giờ cần kế hoạch thu thập từ phiên mới.
