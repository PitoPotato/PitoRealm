# Thống kê học tập PitoRealm

Ưu tiên nâng cấp **Study → Progress** để xem **Hôm nay** và **7 ngày gần nhất**, với tổng thời lượng, tỷ trọng từng môn và các phiên tạo nên con số đó. PitoRealm đã xếp môn theo thời lượng trong tuần lịch. Các phiên đã lưu có đủ dữ liệu để thêm tỷ trọng, biểu đồ theo ngày và lọc lịch sử, dùng được cả trên tệp lưu cũ. Khảo sát ngày 12/12/2026 dựa trên tài liệu chính thức của tám ứng dụng và mã nguồn PitoRealm. Chưa chạy thử các ứng dụng trong lần khảo sát này.

## Các timer thường cho xem thời lượng theo kỳ và theo môn

| Ứng dụng | Tính năng đã xác nhận |
| --- | --- |
| Forest | Tổng thời gian và thói quen theo ngày, tuần, tháng. Phân bổ và lọc phiên theo nhãn, kèm streak và lịch sử rừng. [Forest](https://www.forestapp.cc/), [Google Play](https://play.google.com/store/apps/details?gl=US&hl=en_US&id=cc.forestapp) |
| Focus To-Do | Tỷ lệ thời gian theo dự án, lịch ngày/tuần/tháng, xu hướng thời gian và đầu việc đã xong, biểu đồ các khoảng tập trung. [Focus To-Do](https://www.focustodo.cn/), [Google Play](https://play.google.com/store/apps/details?gl=us&hl=en&id=com.superelement.pomodoro) |
| Study Bunny | Tổng quan tháng theo màu môn, các khối giờ học theo tuần. Có thể xem, sửa hoặc nhập bù phiên trong lịch tuần. [Study Tracker](https://www.superbyte.site/tutorial) |
| Yeolpumta (YPT) | Ghi thời lượng theo môn, ngày/tuần/tháng, lịch học trong ngày, màu theo cường độ và xếp hạng trực tiếp. [Google Play](https://play.google.com/store/apps/details?hl=en-GB&id=com.pallo.passiontimerscoped), [App Store](https://apps.apple.com/us/app/ypt-study-timer-tracker/id1441909643) |
| Focusmeter | Xếp hạng nhãn theo thời lượng, mở từ tháng về tuần và ngày, phân bố theo giờ hoặc thứ, mục tiêu và xuất dữ liệu. [Session Analytics](https://focusmeter.app/features/analytics.html), [Statistics Help](https://focusmeter.app/help/topics/statistics.html) |
| Clockify | Cột theo ngày, biểu đồ tỷ trọng theo nhóm và mở báo cáo chi tiết với bộ lọc của nhóm vừa chọn. [Summary report](https://clockify.me/help/reports/summary-report) |
| Toggl Track | Tổng theo kỳ và bộ lọc, cột theo thời gian và bảng nhóm có thể mở rộng. Tổng tỷ trọng theo nhãn có thể vượt 100% khi một phiên mang nhiều nhãn. [Summary report](https://support.toggl.com/en-us/article/summary-report-1emjk2m/), [Toggl](https://docs.toggl.com/summary-report-in-toggl) |
| RescueTime | Xếp danh mục bằng thanh tỷ trọng, so với kỳ liền trước và biểu đồ theo giờ. Điểm năng suất dựa trên dữ liệu app và website được theo dõi. [Dashboard](https://help.rescuetime.com/article/30-dashboard), [Understanding Your Data](https://help.rescuetime.com/article/461-understanding-your-data) |

Trong bốn timer học tập, cả bốn đều có một cách **phân nhóm phiên** và **xem lại theo kỳ hoặc lịch**. Hai mẫu áp dụng trực tiếp cho PitoRealm là tỷ trọng theo dự án của Focus To-Do và thao tác mở nhật ký đã lọc của Clockify. Hầu hết tài liệu chỉ ghi “tuần” và thiếu chi tiết để xác định đó là tuần lịch hay bảy ngày trượt. Cửa sổ bảy ngày trượt là đề xuất riêng cho PitoRealm. [Focus To-Do](https://www.focustodo.cn/), [Clockify](https://clockify.me/help/reports/summary-report)

## Progress có thể trả lời ngay hôm nay học gì nhiều nhất

Progress hiện có bảy cột tuần lịch, thời lượng mỗi môn và streak. History đã hiển thị nguồn, môn, đầu việc, thời lượng và ghi chú, đồng thời cho nhập bù và sửa môn của phiên. Nâng cấp nên nằm ở Progress. Bấm một môn hoặc một ngày sẽ mở History với bộ lọc tương ứng. [Progress](../src/PitoRealm.Desktop/Panel/StudyBoard.xaml.cs#L203), [History](../src/PitoRealm.Desktop/Panel/StudyBoard.xaml.cs#L294), [Sửa phiên](../src/PitoRealm.Desktop/Panel/StudyBoard.xaml.cs#L385)

| Chọn kỳ | Quy tắc đề xuất | Hiển thị chính |
| --- | --- | --- |
| Hôm nay | Ngày theo giờ địa phương | Tổng thời lượng, số phiên đã lưu và tỷ trọng theo môn |
| 7 ngày gần nhất | Hôm nay và sáu ngày liền trước | Cùng các số liệu, thêm bảy cột theo ngày và khoảng ngày cụ thể |
| Tuần này | Tuần lịch bắt đầu thứ Hai | Tiến độ mục tiêu tuần hiện có |

Ví dụ **2 giờ 30 phút** gồm Toán **90 phút · 60%**, Anh **45 phút · 30%** và Chưa phân loại **15 phút · 10%**. Dùng danh sách thanh ngang giảm dần kèm tên môn và số, để đọc được cả khi các môn có màu gần nhau. Chọn Toán mở đúng các phiên Toán của kỳ đang xem. Chọn một cột ngày mở lịch sử ngày đó.

## Quy tắc tính để đối chiếu được với lịch sử

**Mỗi phiên có tối đa một môn chính.** Mẫu số là tổng thời lượng của tất cả phiên đã ghi trong kỳ, kể cả Chưa phân loại. Tính tỷ trọng từ mili giây rồi mới định dạng phút và phần trăm. Bảng trống hiển thị “Chưa có phiên học trong khoảng này”. Timer, Manual và Imported đều góp vào tổng và hiện nguồn ở chi tiết. Phiên đang chạy góp vào báo cáo sau khi người dùng lưu hoặc timer tự hoàn tất. Các phiên bị bỏ hoặc gián đoạn trước khi lưu chỉ có trong nhật ký sự kiện của thành phố. [Cấu trúc phiên](../src/PitoRealm.Core/SqliteStore.cs#L77), [Lưu phiên timer](../src/PitoRealm.Core/StudyTracking.cs#L133), [Lưu phiên nhập tay](../src/PitoRealm.Core/StudyTracking.cs#L260), [Nhập lịch sử cũ](../src/PitoRealm.Core/StudyJournal.cs#L11), [Hủy phiên](../src/PitoRealm.Core/CityCommands.cs#L142)

**Ngày của phiên là ngày đã ghi trong History.** Ví dụ phiên 40 phút từ 23:30 đến 00:10 đóng góp đủ 40 phút vào ngày kết thúc, theo quy ước hiện tại của Progress. Mini Timer có phép tính tiến độ trong ngày riêng. Tận dụng truy vấn `StudyJournal.WeekTotals` để tổng hợp theo khoảng ngày và mã môn, giữ mili giây tới lúc hiển thị. Thêm điều kiện ngày và mã môn vào truy vấn phân trang của History. [Truy vấn hiện tại](../src/PitoRealm.Core/StudyJournal.cs#L83), [Tổng theo tuần](../src/PitoRealm.Core/StudyJournal.cs#L114), [Ca qua nửa đêm](../tests/PitoRealm.Scenarios/Program.cs#L777), [Tiến độ Mini Timer](../tests/PitoRealm.Scenarios/Program.cs#L854)

## Thứ tự triển khai

| Ưu tiên | Phạm vi và tiêu chí hoàn thành |
| --- | --- |
| **1 · Phân bổ và xem phiên** | Hai kỳ mới mở được từ Progress. Tổng theo ngày, tổng theo môn và History đã lọc khớp nhau trên toàn bộ các trang. Hai phiên 45 giây khác môn cho 50/50. Nhập bù và phiên import có trong tổng. Sửa môn cập nhật ngay. Kiểm tra thêm ngày trống, phiên qua nửa đêm và phiên bị bỏ. |
| **2 · Xu hướng và độ đều** | Thêm lịch nhiệt theo ngày, số ngày có học và so sánh hai khoảng bảy ngày đã kết thúc, lấy đến hôm qua để cả hai đủ ngày. Ví dụ, ngày 05–11/12 có 5 giờ so với 4 giờ ngày 28/11–04/12, chênh lệch +1 giờ. Khi kỳ trước bằng 0, chỉ hiện chênh lệch thời lượng. Có thể thêm mục tiêu riêng từng môn khi người dùng cần theo dõi cân bằng. |
| **3 · Nhịp học trong ngày** | Lưu thời lượng thực học theo từng khung giờ hoặc các đoạn timer hoạt động rồi mới dựng biểu đồ “Bạn học nhiều nhất lúc nào?”. Hiện có mốc bắt đầu/kết thúc và tổng thời lượng nghỉ, trong khi nghỉ và Focus Guard có thể xen giữa phiên. Buổi nhập tay chỉ có ngày và thời lượng. Khi đủ dữ liệu mới, biểu đồ cần ghi rõ từ ngày nào có thống kê theo giờ. [Trạng thái timer](../src/PitoRealm.Core/State.cs#L143), [Nhật ký timer](../src/PitoRealm.Core/CityCommands.cs#L156), [Nhập tay](../src/PitoRealm.Core/StudyTracking.cs#L260) |

Xếp sau phần thống kê cá nhân là **xuất CSV theo kỳ**, dùng lại bộ lọc khi cần lấy dữ liệu ra ngoài, cùng **phòng học và xếp hạng**, vốn cần tài khoản và cơ chế chia sẻ dữ liệu.
