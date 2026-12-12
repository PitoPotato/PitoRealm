# Thống kê nâng cao trong app đo thời gian

Đối chiếu tài liệu chính thức của Focusmeter, Clockify, Toggl và RescueTime vào ngày 12/12/2026. Phạm vi là hành vi được công bố trong tài liệu và suy luận thiết kế cho PitoRealm.

## Người dùng tìm nhóm chiếm nhiều thời gian nhất bằng cách nào?

### Kết luận

Focusmeter và RescueTime cho hai ví dụ trực tiếp về xếp nhóm theo thời lượng. Clockify và Toggl bổ sung thao tác đi từ tổng hợp đến từng bản ghi cùng quy tắc tính tỷ trọng.

### Kết quả có nguồn

- **Focusmeter** xếp tag theo thời gian, hiển thị 5 tag đầu và tách thời gian tập trung với thời gian nghỉ trong thống kê tag. Bản Pro mở rộng danh sách, lọc sâu theo một tag và chọn khoảng ngày tùy chỉnh. Tag có thể lưu trữ để ẩn khỏi bộ chọn và vẫn hiện trong lịch sử. [Session Tags](https://focusmeter.app/features/session-tags.html), [Session Analytics](https://focusmeter.app/features/analytics.html).
- **Clockify** hiển thị tổng theo từng ngày bằng cột và cơ cấu theo dự án, tag hoặc tiêu chí khác bằng biểu đồ tròn. Có thể mở rộng nhóm con trong bảng hoặc bấm một nhóm để mở báo cáo chi tiết với bộ lọc tương ứng. Bộ chọn có mốc dựng sẵn, khoảng tùy chọn, nút lùi/tiến và bộ lọc bản ghi thiếu tag. [Summary report](https://clockify.me/help/reports/summary-report), [Filter reports](https://clockify.me/help/reports/filtering-reports).
- **Toggl Track** trình bày tổng thời lượng, cột theo kỳ, biểu đồ tỷ trọng và bảng nhóm có thể sắp xếp, mở nhóm con. Tài liệu Summary của Toggl giải thích rằng phần trăm dùng tổng của khoảng và bộ lọc đang xem. Nếu nhóm theo tag và một bản ghi có nhiều tag, bản ghi xuất hiện ở từng tag nên tổng tỷ trọng các hàng có thể vượt 100%. [Toggl Track Summary Report](https://support.toggl.com/en-us/article/summary-report-1emjk2m/), [Toggl Summary Report](https://docs.toggl.com/summary-report-in-toggl).
- **RescueTime** đặt thời lượng đã ghi và cơ cấu danh mục trên cùng dashboard. Mỗi danh mục có một thanh biểu thị tỷ trọng, xếp từ lớn xuống nhỏ. Người dùng có thể mở dữ liệu hoạt động chi tiết từ tổng thời gian. [Your Dashboard](https://help.rescuetime.com/article/30-dashboard), [Navigating the RescueTime Website](https://help.rescuetime.com/article/455-navigating-the-rescuetime-website).

### Suy luận cho PitoRealm

- Dùng một môn chính cho mỗi phiên để các phần cộng thành 100%. Tính `% = thời gian của môn / tổng thời gian học trong kỳ` với hàng **Chưa gắn môn** cho phiên chưa được phân loại. Giữ thời gian chưa làm tròn đến lúc hiển thị. Khi tổng bằng 0, hiển thị trạng thái trống.
- Thanh ngang kèm tên, thời lượng và % dễ đọc khi có nhiều môn. Bấm môn để mở lịch sử đã lọc trong đúng khoảng ngày. Nếu nhóm **Khác** xuất hiện trên biểu đồ để tiết kiệm chỗ, vẫn có thể mở danh sách đủ môn.

### Khoảng trống

- Các nguồn trên đủ mô tả hành vi nhưng thiếu số liệu về mức sử dụng từng loại biểu đồ hoặc hiệu quả học tập của người dùng.

## App cho thấy thay đổi theo kỳ và thói quen ra sao?

### Kết luận

RescueTime là ví dụ rõ nhất về thay đổi so với kỳ trước. Focusmeter cho phép đi sâu từ tổng tháng về lịch sử ngày và xem phân bố theo giờ, thứ.

### Kết quả có nguồn

- **RescueTime** mặc định mở hôm nay, chuyển được sang tuần/tháng/năm. Ô tổng thời gian cho biết chênh lệch so với kỳ liền trước. Phần chi tiết có phân bố theo giờ trong ngày, xu hướng danh mục qua các tuần và mục tiêu. [Your Dashboard](https://help.rescuetime.com/article/30-dashboard).
- **Focusmeter** có tổng ngày/tuần/tháng, thao tác tháng → tuần → ngày, biểu đồ giờ/thứ và streak. Ở ngày, vòng 24 giờ biểu diễn giờ và độ dài từng hoạt động, kèm dòng thời gian chi tiết. Các ngày đạt mục tiêu phút học được đánh dấu trên lịch và có tỷ lệ hoàn thành. [Session Analytics](https://focusmeter.app/features/analytics.html), [Statistics Help](https://focusmeter.app/help/topics/statistics.html).
- **Toggl Track** có các khoảng đặt sẵn như hôm nay, hôm qua, tuần này và các khoảng dài hơn, hỗ trợ khoảng ngày tự chọn và lùi/tiến trong khi duy trì bộ lọc. [Selecting a Date Range](https://community.toggl.com/t/selecting-a-date-range/54).

### Suy luận cho PitoRealm

- Với **7 ngày gần nhất**, hiển thị tổng, chênh lệch phút so với 7 ngày liền trước và 7 cột theo ngày. Chính sách so sánh ngày đang diễn ra cần rõ từ UI. Có thể lấy đến cùng giờ địa phương ở ngày cuối của hai khoảng để so sánh cùng độ dài. Với **Hôm nay**, dùng nhãn “so với cùng giờ hôm qua”. Nếu kỳ trước bằng 0, dùng chênh lệch phút và bỏ tốc độ tăng %.
- Khi có đủ mẫu, trình bày **khung giờ học nhiều nhất** hoặc bảng thứ × giờ dựa trên phút đã ghi. Chỉ xem đây là mô tả thói quen. Nếu dữ liệu chỉ có mốc bắt đầu và thời lượng, cần xác định cách phân bổ phiên qua nửa đêm và phiên có khoảng tạm dừng trước khi gọi đó là lịch sử theo giờ chính xác.

### Khoảng trống

- RescueTime xác nhận có so kỳ liền trước. Tài liệu công khai chưa nêu cụ thể cách khớp thời điểm cắt của kỳ hiện tại còn dở. So cùng giờ là đề xuất cho PitoRealm.

## Tính năng nào chỉ cần dữ liệu timer?

### Kết luận

Thời lượng, tỷ trọng môn, xu hướng, lịch sử có lọc và xuất phiên đều có thể xây từ bản ghi timer. Xếp hạng app gây xao nhãng và điểm năng suất kiểu RescueTime cần dữ liệu hoạt động khác.

### Kết quả có nguồn

- **Focusmeter** giữ dữ liệu trên thiết bị, hoạt động ngoại tuyến và xuất các phiên ra CSV hoặc JSON từ Settings. Timeline cho phép thêm, sửa và xóa bản ghi với giờ bắt đầu, giờ kết thúc, thời lượng và tag. [Session Analytics](https://focusmeter.app/features/analytics.html), [Statistics Help](https://focusmeter.app/help/topics/statistics.html).
- **Clockify** xuất báo cáo đã lọc dưới dạng PDF, CSV hoặc Excel. CSV và Excel cần gói trả phí theo chính sách hiện hành. [Filter reports](https://clockify.me/help/reports/filtering-reports), [Updates to Clockify Free Plan](https://clockify.me/help/administration/billing/updates-to-clockify-free-plan).
- **RescueTime** gán app và website được theo dõi vào nhóm và mức năng suất. Dữ liệu này cấp đầu vào cho danh sách hoạt động hàng đầu và điểm Productivity Pulse. [Navigating the RescueTime Website](https://help.rescuetime.com/article/455-navigating-the-rescuetime-website), [Understanding Your Data](https://help.rescuetime.com/article/461-understanding-your-data).

### Suy luận cho PitoRealm

- Bản đầu có thể dùng thời gian đã lưu, trạng thái phiên và môn để trả lời **học bao lâu, tập trung vào môn nào, thay đổi ra sao, con số đến từ các phiên nào**. CSV theo khoảng, mục tiêu theo môn và phân tích khung giờ có thể bổ sung khi luồng xem thống kê đã ổn định.
- Để đánh giá xao nhãng hoặc chất lượng học cần định nghĩa chỉ số và tín hiệu riêng. Chỉ số hoàn thành phiên là một tín hiệu hành vi của timer. Nó hữu ích khi được gọi đúng tên.

### Khoảng trống

- Phạm vi nghiên cứu công khai chưa kiểm tra bản cài đặt, nên mô tả dựa vào tài liệu và các trường hợp có nguồn trực tiếp.
