# Đối chiếu các app timer học tập

Khảo sát tài liệu do nhà phát triển cung cấp ngày 12/12/2026, gồm Forest, Focus To-Do, Study Bunny và Yeolpumta (YPT). Các nhận định về thao tác cụ thể dựa trên mô tả công khai.

## Người dùng xem và so sánh thời gian học theo kỳ nào?

### Kết luận

Ngày, tuần và tháng xuất hiện rõ ở ba app. Study Bunny đặt tổng quan theo tháng cạnh lịch học chi tiết theo tuần.

### Bằng chứng

- **Forest** tổng hợp thời gian tập trung, thói quen theo ngày, tuần, tháng và chuỗi ngày tập trung. Lịch sử rừng ảo có các kỳ tuần, tháng và năm. [Forest FAQ](https://www.forestapp.cc/), [Forest trên Google Play](https://play.google.com/store/apps/details?gl=US&hl=en_US&id=cc.forestapp)
- **Focus To-Do** báo cáo tổng thời gian tập trung, số việc đã xong, xu hướng của hai số liệu, biểu đồ Gantt của các khoảng tập trung và lịch xem thời gian đã ghi theo ngày, tuần, tháng. Website xác nhận có xem thời gian và tỉ lệ theo dự án. [Focus To-Do](https://www.focustodo.cn/), [Focus To-Do trên Google Play](https://play.google.com/store/apps/details?gl=us&hl=en&id=com.superelement.pomodoro)
- **Study Bunny** mặc định mở tổng quan tháng dạng thanh ngang theo màu môn. Chế độ tuần trình bày các khối học theo giờ trong ngày, có thể bấm vào từng khối. Nút ở tổng quan cho phép mở số liệu học hoặc đổi thang giờ của biểu đồ. [Hướng dẫn Study Tracker của SuperByte](https://www.superbyte.site/tutorial)
- **YPT** tự lưu phiên vào thống kê theo môn, ngày, tuần và tháng. Daily planner đặt các phiên vào thời khóa biểu cùng danh sách việc cần làm. Trong thống kê, thời lượng học nhiều hơn được thể hiện bằng màu đậm hơn. [YPT trên Google Play](https://play.google.com/store/apps/details?hl=en-GB&id=com.pallo.passiontimerscoped), [YPT trên App Store](https://apps.apple.com/us/app/ypt-study-timer-tracker/id1441909643)

### Suy luận cho PitoRealm

- Đặt tổng thời lượng cùng kỳ ngay trên đồ thị để người dùng đọc độ lớn tuyệt đối trước khi so sánh tỉ trọng. Dùng dòng thời gian cho một ngày và cột theo ngày cho nhiều ngày. Cả hai có thể mở cùng danh sách phiên giúp giải thích số tổng.
- Ghi rõ **7 ngày gần nhất** và khoảng ngày trên giao diện. Khi cần so xu hướng, đối chiếu với bảy ngày liền trước theo cùng quy tắc ngày địa phương và đánh dấu hôm nay đang diễn ra.

### Khoảng trống bằng chứng

- Các nguồn đã đọc thường gọi là ngày, tuần và tháng. Chúng thiếu đặc tả để kết luận tuần ứng dụng là bảy ngày trượt, tuần lịch hay bắt đầu vào thứ mấy.

## Phân loại và chỉnh dữ liệu phiên diễn ra như thế nào?

### Kết luận

Các app gắn phiên với nhãn, môn hoặc dự án. Focus To-Do xác nhận trực tiếp có tỉ lệ thời gian theo dự án. Study Bunny giải thích chi tiết cách đặt nhãn trước phiên và sửa sau phiên.

### Bằng chứng

- **Forest** cho gán nhãn như Study, Work, Writing vào phiên, lọc báo cáo theo nhãn và xem thời gian được phân bổ giữa các nhãn. FAQ ghi nhãn tùy chỉnh là tính năng của Pro/Plus. [Forest FAQ](https://www.forestapp.cc/)
- **Focus To-Do** cho chọn công việc trước khi bấm giờ, tổ chức thành dự án và xem tỉ lệ thời gian giữa các dự án trong phần lịch sử. [Focus To-Do](https://www.focustodo.cn/), [Focus To-Do trên Google Play](https://play.google.com/store/apps/details?gl=us&hl=en&id=com.superelement.pomodoro)
- **Study Bunny** cho chọn thẻ màu và tên môn ngay trong thiết lập timer. Tracker tự ghi thời lượng bằng timer. Ở chế độ tuần, người dùng bấm vào khối để sửa màu, giờ bắt đầu hoặc kết thúc, và có thể nhập bù nếu quên bật timer. Hướng dẫn chỉ định chế độ tuần để sửa dữ liệu và một thao tác riêng trong cài đặt để trừ xu vô tình nhận. [Hướng dẫn timer và Study Tracker của SuperByte](https://www.superbyte.site/tutorial)
- **YPT** đo giờ theo môn và lưu mọi phiên tự động vào thống kê và planner. [YPT trên Google Play](https://play.google.com/store/apps/details?hl=en-GB&id=com.pallo.passiontimerscoped)

### Suy luận cho PitoRealm

- Một môn chính tùy chọn cho từng phiên, giữ màu ổn định trên timer, cột theo ngày và nhật ký. Hỗ trợ chọn lại môn gần nhất và đổi môn của phiên ngay từ nhật ký để người dùng có thể phân nhóm dần.
- Xếp môn theo thời lượng giảm dần, mỗi hàng hiện tên, số phút/giờ và phần trăm. Mẫu số là thời gian học đủ điều kiện của đúng kỳ, gồm cả hàng **Chưa phân loại**. Chẳng hạn, 150 phút gồm Toán 90 phút (60%), Anh 45 phút (30%) và Chưa phân loại 15 phút (10%). Bấm vào một hàng để xem các phiên đóng góp vào số đó.
- Nếu làm tính năng nhập bù, ghi rõ nguồn phiên là nhập tay và giữ giao dịch thưởng của timer độc lập. Trường hợp chỉ cần sửa môn có thể hỗ trợ trước tính năng sửa thời lượng hoặc nhập bù.

### Khoảng trống bằng chứng

- Mô tả Forest và YPT xác nhận nhóm thời lượng theo môn/nhãn. Các nguồn chính thức đã đọc thiếu chi tiết để kết luận về công thức phần trăm, biểu đồ donut, phiên bị hủy hay quy tắc nhiều nhãn của từng app.

## Thống kê tạo động lực và giúp đọc nhịp học như thế nào?

### Kết luận

Forest cho thấy chuỗi và thành quả trực quan. YPT dùng màu, lịch biểu và so sánh xã hội. Các chế độ này trả lời những câu hỏi khác nhau về phân bổ, nhịp học và duy trì thói quen.

### Bằng chứng

- **Forest** hiện mỗi phiên tập trung thành một cây, có Forest Timeline, streak, thử thách ngày/tháng, phòng tập trung chung và bảng xếp hạng. [Forest FAQ](https://www.forestapp.cc/), [Forest trên Google Play](https://play.google.com/store/apps/details?gl=US&hl=en_US&id=cc.forestapp)
- **YPT** hiển thị mức thời lượng học qua độ đậm của màu, có nhóm xem trạng thái/hoạt động học của bạn bè và bảng xếp hạng trực tiếp theo nhóm đối tượng học. [YPT trên App Store](https://apps.apple.com/us/app/ypt-study-timer-tracker/id1441909643)
- **Study Bunny** đặt Tracker cạnh hệ xu mua vật phẩm cho thỏ. Chế độ tuần cho xem khối giờ học thực tế theo màu môn. [Study Bunny của SuperByte](https://www.superbyte.site/about), [Hướng dẫn Study Tracker của SuperByte](https://www.superbyte.site/tutorial)

### Suy luận cho PitoRealm

- Tận dụng thành phố và streak hiện có làm ngữ cảnh. Dùng tổng thời lượng, môn học nhiều nhất và số ngày có học để đọc nhanh, sau đó mở theo ngày hoặc theo môn để tìm phiên cụ thể.
- Sau khi phân bổ theo môn đã đủ dữ liệu, thử lịch nhiệt theo ngày cho tính đều đặn và khung giờ trong ngày cho nhịp học. Hiển thị chính xác số phút và tên môn cùng màu để vẫn đọc được khi khó phân biệt màu. Mô tả quan sát theo thời lượng đã ghi, ví dụ **Bạn học nhiều nhất vào 19–21h trong 30 ngày qua**.
- Phòng học và bảng xếp hạng phục vụ động lực xã hội. Ưu tiên thấp hơn cho yêu cầu theo dõi cá nhân vì cần định danh người dùng và chia sẻ dữ liệu.

### Khoảng trống bằng chứng

- Cường độ màu ở YPT được xác nhận. Phần mô tả không đủ để xác định cấu trúc lưới giờ × thứ, ngưỡng màu hoặc cách chuẩn hóa mỗi kỳ.
- Thử thách Forest và xếp hạng YPT xác nhận các cách tạo động lực. Khảo sát tài liệu không đo tác động lên điểm số hay chất lượng học.
