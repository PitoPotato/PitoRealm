# Dải thành phố pixel và phiên tập trung

## Mẫu desktop nào gần nhất với PitoRealm?

### Takeaway

Lowtown cho thấy cách làm một đường chân trời pixel trong dải neo sát taskbar. Desktopia gần hơn về quyền quyết định xây và phòng vệ, còn Rusty's Retirement và My Little Life cho thấy cách giảm việc đòi hỏi chú ý trong khi người dùng làm việc.

### Cited Findings

- **Lowtown của WizardingGames.** Dải 2D pixel phía trên taskbar Windows phát triển qua bảy thời kỳ, từ lều vải đến nhà gỗ, nhà gạch và cao ốc kính thép. Dân tự xây, cửa sổ sáng vào buổi tối, cửa sổ game cho click xuyên và mờ đi gần con trỏ. Nhà phát triển mô tả game là mô phỏng tự vận hành, không có giao chiến hay thua cuộc. Trang chính thức có mục “Download Lowtown Demo” và ghi bản đầy đủ dự kiến 11/02/2027. SteamDB ghi gói demo Free on Demand, AppID 5441710. [Trang Steam của WizardingGames](https://store.steampowered.com/app/5425240/Lowtown/) · [Gói demo trên SteamDB](https://steamdb.info/sub/1878028/)
- **Desktopia.** Mô phỏng làng trung cổ tiến triển ở cạnh dưới desktop, cho đổi kích thước cảnh và bật tùy chọn luôn ở trên cửa sổ khác. Các bảng điều khiển nổi có thể di chuyển và đổi cỡ. Người chơi tuyển và nâng cấp lính, tham gia chiến đấu hoặc để NPC hành động. [Trang Steam của nhà phát triển Desktopia](https://store.steampowered.com/app/2018130/Desktopia_A_Desktop_Village_Simulator/)
- **Rusty's Retirement.** Cảnh nông trại chạy trong một dải dưới màn hình. Có zoom và chế độ mang tên Focus Mode làm chậm sản xuất, còn robot tự chăm vườn giữa những lần người chơi kiểm tra. Đây là ví dụ cho cách điều tiết mức độ chuyển động, trong khi cốt lõi kinh tế là sản xuất và bán nông sản, nhiên liệu trong game. [Trang của Mister Morris Games](https://mistermorris.games/) · [Trang Steam](https://store.steampowered.com/app/2666510/Rustys_Retirement/)
- **My Little Life.** Nhà phát triển định vị game là mô phỏng nhân vật sống ở cạnh dưới màn hình. Nhân vật tự sinh hoạt, người chơi giữ các quyết định quan trọng và game thiết kế để tránh popup lớn hay tình huống phải xử lý ngay. [Trang Steam của 9FingerGames](https://store.steampowered.com/app/2834600/My_Little_Life/)
- **Townlet.** Dải làng pixel Windows có nhân vật cao bảy pixel, bắt đầu từ một đống lửa và mở rộng thành thị trấn có thành lũy. Tài liệu công khai ghi nó hiện cùng desktop và mờ đi khi mở cửa sổ toàn màn hình. Đây là ví dụ hình ảnh rất nhỏ vẫn diễn đạt cư dân, quy mô và công trình mốc. [Trang Steam của nhà phát triển Townlet](https://store.steampowered.com/app/5465230/Townlet/)

### Inferences

- Đề xuất một nền đường chạy ngang. Dùng **hình mái, chiều cao và vật liệu** để phân cấp nhà ngay cả khi mọi cửa sổ đều tắt. Nhà đồng gồm mái tôn, vách gỗ chắp vá, nhà cấp bốn. Bạc gồm nhà gạch 2–3 tầng, dãy trọ, chung cư thấp tầng. Vàng tạo một điểm nhô lên rõ ràng với cao ốc kính. Cấp xây dựng và tình trạng vận hành cần hai bộ dấu hiệu khác nhau.
- Đề xuất ưu tiên một góc hoặc một đoạn ngắn thấy ở cạnh taskbar khi dùng app khác. Lúc học, dải click xuyên ngoài nút timer hay điểm mở bảng quản lý được chỉ định. Bảng xây, kho và phòng vệ mở khi người chơi chủ động bấm, ưu tiên quản lý trước và sau phiên. Cảnh đang học chỉ giữ Pito, timer, vài chuyển động chậm, trạng thái hạ tầng và một dấu mối nguy đã được lập lịch.
- Trên Windows, cần phân biệt overlay nổi với AppBar dành chỗ trên desktop. Với mục tiêu ít can thiệp, thử overlay neo vào vùng làm việc của màn hình trước. Tài liệu Microsoft mô tả AppBar lấy một phần vùng desktop cho riêng nó và chỉ ra GetMonitorInfo để truy xuất vùng làm việc khả dụng. [Win32 Application Desktop Toolbars](https://learn.microsoft.com/en-us/windows/desktop/shell/application-desktop-toolbars) · [SHAppBarMessage](https://learn.microsoft.com/en-us/windows/win32/api/shellapi/nf-shellapi-shappbarmessage)

### Gaps

- Chưa cài và chạy thử Lowtown; căn cứ về demo là mục tải trên trang chủ và metadata gói. Chưa có kiểm thử thực tế về cách các dải cạnh taskbar tương tác với Chrome tối đa hóa, taskbar tự ẩn, DPI cao hay nhiều màn hình trong môi trường của PitoRealm.

## Làm sao cho tiến độ và xuống cấp đều nhìn thấy?

### Takeaway

Tách phần tích lũy khỏi trạng thái vận hành là quyết định chính. Hình dáng công trình cho thấy sự phát triển đã xây được, con đường mở thêm cho thấy giờ học đã tích lũy và dấu hiệu tại chỗ cho biết khu nào cần xử lý.

### Cited Findings

- Lowtown dùng quá trình đổi vật liệu và hình dáng công trình để biểu thị giai đoạn phát triển. Cửa sổ bật vào buổi tối cũng là một hiệu ứng đời sống có thể trùng với dấu hiệu điện, nên nếu dùng ánh sáng cửa sổ để đọc thiếu điện, thiết kế PitoRealm cần làm rõ ngữ cảnh. [Steam Lowtown](https://store.steampowered.com/app/5425240/Lowtown/)
- Hướng dẫn tiếp cận game của Microsoft yêu cầu tránh dùng màu làm dấu hiệu duy nhất. Hướng dẫn Windows cũng lưu ý độ tương phản của số liệu và chữ, hỗ trợ tương phản cao và DPI. [Xbox Accessibility Guideline 102](https://learn.microsoft.com/en-us/gaming/accessibility/xbox-accessibility-guidelines/102) · [Windows Inclusive Design](https://learn.microsoft.com/en-us/windows/apps/design/accessibility/designing-inclusive-software)

### Inferences

- Đề xuất mỗi phiên nhận thưởng hợp lệ cũng tiến một đoạn **nền đường, mốc khu hoặc khung ô đất** dựa trên số phút đã hoàn thành. Mua nhà riêng bằng xu. Nhờ vậy phiên vừa xong vẫn để lại dấu vết khi xu được dành mua điện nước. Gợi ý đường phố dài thêm trái sang phải, các khu hoàn thành gom thành cụm ở đầu dải, khu hiện tại là phần chiếm chỗ chính. Một tổng thời lượng có thể mở kiểu chú giải để trả lời chính xác đã học bao lâu, vì hai người học bằng nhau có thể xây khác nhau.
- Đề xuất **điện thiếu** biểu thị bằng dãy cửa sổ mất sáng kèm icon tia điện bị ngắt. **Nước thiếu** biểu thị bằng bể hoặc đài phun thấp nước kèm icon giọt rỗng. **Mối nguy** có biểu tượng và thời điểm dự kiến. **Bỏ hoang** hiện ván che cửa, **hư hại** có mái vỡ hoặc giàn sửa. Tình trạng quan trọng phải phân biệt được ở ảnh đen trắng. Ưu tiên một dấu theo khu thay vì số riêng trên từng căn.
- Cư dân có thể sống động bằng vài hoạt cảnh ngắn. Khi chế độ học bật, giảm số chuyển động đồng thời và báo qua biểu tượng tĩnh. Kết thúc phiên gom lại thành đúng một dòng thay đổi, ví dụ “+1 đồng, mở ô đất, còn 2 ngày nước”, để tiết kiệm thời gian thao tác.
- Kiểm chứng đề xuất bằng ảnh ở cỡ hiển thị thật, mở cùng app học. Trong một lần liếc khoảng 3 giây, người thử phải đoán đúng khu phát triển hơn và chỉ đúng một vấn đề. Thử ảnh xám cho tín hiệu trạng thái, cỡ thu gọn ở DPI 100% và 150%, và một chuỗi bắt đầu phiên khi overlay đang nằm trên cửa sổ học. Các mốc kiểm tra này là tiêu chí thiết kế đề xuất, không phải kết quả thử nghiệm.

### Gaps

- Chưa có bằng chứng cho số ô nhà, chiều cao pixel tối ưu hoặc ngưỡng ba giây với người dùng của PitoRealm. Đây là giả thuyết có thể kiểm qua mockup, sau đó kiểm lại trên desktop bản Windows.

## Móc thưởng vào phiên học mà vẫn giữ nhịp yên?

### Takeaway

Các ứng dụng gần nhất chứng minh thiết kế kết hợp phiên tập trung với một thay đổi dễ thấy đã có tiền lệ. Chúng không chứng minh cơ chế thua hay ba loại xu cải thiện khả năng học.

### Cited Findings

- **Pixeldoro** gắn Pomodoro với xu dùng để mua nội thất, trang trí hay mở phòng, sau đó sắp lại ở chế độ chỉnh sửa. Trang chính thức có ảnh màn hình nhận xu khi phiên kết thúc. [Pixeldoro](https://pixeldoro.io/)
- **Focus Grove** ghép Pomodoro và danh sách việc với mô phỏng nông trại dưới màn hình. Trang nhà phát triển mô tả hoàn thành việc ngoài đời giúp mở phần thưởng và mở rộng nông trại, chưa mô tả quy tắc ba loại tiền hoặc mất công trình vì bỏ phiên. [Steam Focus Grove](https://store.steampowered.com/app/4030830/Focus_Grove/)
- **Pomogame** mô tả desktop build Windows dưới dạng overlay trong suốt luôn ở trên, click xuyên trừ phần HUD. Robot đào tài nguyên khi bộ hẹn giờ chạy và có bản demo web mô phỏng phần desktop. Nó là đối chiếu tốt về cửa sổ nổi, phần tài nguyên của nó phát triển trong phiên. [Trang itch.io của nhà phát triển](https://leuraupp.itch.io/pomogame)
- **Pavavimol và cộng sự (MindTrek 2024)** so sánh Focus Quest, Forest và Study Bunny, phân tích đánh giá Google Play và thấy cảm nhận về hiệu quả gamification có cả tích cực lẫn tiêu cực. Phương pháp là nghiên cứu ca và phản hồi tự báo cáo. [Bài báo ACM](https://doi.org/10.1145/3681716.3681717) · [Cổng nghiên cứu Đại học Tampere](https://researchportal.tuni.fi/en/publications/focus-at-play-exploring-gamification-through-a-case-study-of-narr/)

### Inferences

- Đề xuất dùng quy trình **chọn mốc → tập trung → nhận đúng đồng của mốc → thao tác ngắn**. Tháp và đội bảo vệ giải quyết mối nguy tự động theo cấu hình đã đặt. Một cảnh báo nhẹ có thể chờ đến lúc xem sau phiên. Khi cần gấp, người chơi phải có lựa chọn trích dự trữ, học một phiên tiếp, hoặc chấp nhận khu tạm xuống cấp. Việc phải duy trì cần tạo lý do quay lại thay vì buộc nhìn liên tục vào overlay.
- Giữ một ví tiền với ba số dư riêng, chữ Đồng/Bạc/Vàng và dấu hình khác nhau. Dùng bảng mua có nhóm Nhà ở, Hạ tầng, Phòng vệ. Mỗi nhóm hoặc cả ba cấp theo quyết định cân bằng, nhưng **mỗi cấp xu phải có một kiểu nhà ở có thể mua** để nhìn được kết quả ở phố, kể cả đồng rẻ nhất.

### Gaps

- Chưa có nghiên cứu trực tiếp cho thấy buộc chọn phiên 180 phút để đổi vật phẩm độc quyền cải thiện tập trung, hay mức decay nào phù hợp với mục tiêu này. Chỉ có thể trình bày đó là quy tắc người dùng chọn và đánh giá qua thử nghiệm, tương tự với tốc độ chuyển động và thời điểm báo sau phiên.
