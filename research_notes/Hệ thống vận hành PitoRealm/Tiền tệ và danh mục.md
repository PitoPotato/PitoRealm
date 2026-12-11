# Tiền tệ, công trình và tiến độ PitoRealm

## Ba ví độc lập có tạo ra lựa chọn đáng giữ không?

### Takeaway

Một phiên học trả đúng một xu của mốc đã chọn, với mỗi loại xu có danh mục nhà riêng. Giữ tỷ giá đề xuất 1 vàng → 3 bạc và 1 bạc → 2 đồng để quy đổi xuống có ích lúc thiếu, trong khi các công trình hiếm tạo lý do giữ nguyên xu.

### Cited Findings

- Pixeldoro mô tả phiên tập trung hoàn thành tạo xu, sau đó người chơi dùng xu vào nội thất, trang trí và các phòng. Màn hình nhận xu và cửa hàng là hai bước nhìn thấy được trên trang giới thiệu. [Pixeldoro](https://pixeldoro.io/)
- Mỗi loại nhà trong *Cities: Skylines II* đáp ứng mật độ khác nhau. Nhà đổi diện mạo theo bậc và công trình biểu tượng có điều kiện mở khóa cá biệt. *Anno 1800* duy trì nhu cầu về lao động ở các bậc thấp song song với bậc cao. [Paradox về phân khu và công trình biểu tượng](https://www.paradoxinteractive.com/games/cities-skylines-ii/features/zones-signature-buildings) · [Ubisoft về các tầng dân cư](https://news.ubisoft.com/en-us/article/6z7wAll2mXTdQtp79h2B2x/anno-1800-console-edition-4-tips-for-getting-started)
- Warframe dùng Steel Essence thu từ hoạt động The Steel Path cho danh mục Steel Path Honors, trong đó có bản vẽ và phụ kiện riêng. Đây là đối chiếu cho tiền tệ dành cho một nhóm phần thưởng xác định. [Digital Extremes về Steel Path Honors](https://www.warframe.com/en/patch-notes/switch/28-2-0)
- Machinations phân biệt nguồn tạo, nơi tiêu và phép chuyển đổi. Mô hình Play chạy nhiều bước để kiểm tra tích lũy hoặc thiếu hụt. [Machinations về mô hình kinh tế](https://machinations.io/selected-models/game-economy) · [Tài liệu converter của Machinations](https://machinations.io/docs/converters-traders)

### Inferences

Các số dưới đây là cấu hình đề xuất để xây bản đầu. Ký hiệu C là đồng, S là bạc, G là vàng.

| Phiên chọn trước | Tiền khi kết thúc đủ thời lượng | Phút tiến độ |
|---|---|---|
| 30 phút | 1 C | 30 |
| 60 phút | 1 S | 60 |
| 180 phút | 1 G | 180 |
| Hủy trước hạn | 0 | 0 |

- Khởi đầu ba số dư bằng 0. Một phiên cam kết duy nhất đang chạy, mốc trả thưởng bất biến. Khi đủ một phiên, nhận tiền và ghi phút tiến độ đúng một lần, kể cả app khởi động lại sau khi đã ghi. 3 × 60 phút là 3 S, 6 × 30 phút là 6 C. Cả hai thực sự khác 1 G về danh mục. Lãi, thuế NPC, tiêu diệt mối nguy, bán công trình, streak, điểm cấp và thành tựu đều chỉ có thể cung cấp cảnh/ghi nhận. Nguồn phát hành xu mới duy nhất là hoàn thành phiên hợp lệ. Thành phố hỏng vẫn mở phiên bình thường.
- Hai thao tác ví duy nhất ngoài trả thưởng và tiêu tiền là **G → S ×3** và **S → C ×2**. Ví xem trước trước/sau và xác nhận từng phép. 10 S đổi được 20 C còn 10 G đổi hết xuống được 30 S hoặc 60 C theo hai bước. Mua bán chỉ chấp nhận đúng loại xu niêm yết. Nếu đang thiếu đúng loại, dẫn sang phép đổi hoặc sang bản xem trước chi phí, giữ xác nhận tách riêng. Tiền trong ví không bị đợt tấn công lấy.
- Chuẩn hóa giá cơ hội để kiểm phép tính với đơn vị nội bộ 1 C = 30 phút, 1 S = 60 phút, 1 G = 180 phút. Đổi xuống giữ nguyên giá cơ hội tối thiểu nhưng bỏ cơ hội mua đồ hiếm. Không hiện cấu trúc này như ví thứ tư hay đường quy ngược. 10 C, 10 S, 10 G trực tiếp cần 5, 10, 30 giờ học hợp lệ tối thiểu, trước các khoản khác và nếu chọn đúng từng mốc.
- Xem trước đất, công suất, giá và ngân sách vận hành. Sau khi xác nhận, tạo công trình cùng lúc với trừ tiền. Xây mới, đặt lại vị trí và nâng cấp kiểm tra lô liền kề, giới hạn công suất, công trình trùng, giới hạn từ sở hữu và cấp mở khóa.
- Ví dùng số nguyên, lưu lịch sử phát hành/đổi/chi bất biến cùng số dư hoặc dựng lại số dư từ lịch sử. Khóa idempotency của thưởng theo `session_id`, của thao tác theo `action_id`, và ghi trừ/tạo đối tượng/ghi chuyển sang trạng thái thành công trong cùng giao dịch. Gọi lại trả kết quả đã ghi. Chỉ tăng số dư khi ghi được bản ghi thưởng mới. [Giao dịch SQLite](https://www.sqlite.org/lang_transaction.html) · [Ràng buộc xung đột SQLite](https://www.sqlite.org/lang_upsert.html)

### Gaps

- Không có phép đối chiếu nào xác lập giá tiền hoặc mức tối ưu cho người học PitoRealm. Các ví dụ bên trên xác nhận cơ chế đã dùng ở sản phẩm khác, còn giá và khó dễ của từng mốc cần thử người chơi.

## Mỗi mốc tiền mua được gì?

### Takeaway

1 C, 1 S và 1 G đã mua được nhà thực, trong khi 10 S và 10 G có công trình mang tính cột mốc riêng hoặc nhiều mục vừa giá. Một phố có nhà mái tôn bên cạnh cao ốc là lựa chọn về diện tích, tải và kiểu dáng.

### Cited Findings

- *Lowtown* có mô tả cảnh pixel từ lều đến nhà cao tầng ở ngay trên taskbar Windows. Trang Steam chính thức có mục tải demo và ghi phát hành đầy đủ dự kiến 11/02/2027 tại lúc tra cứu. Dùng làm tham chiếu độ tương phản hình dáng và cách nằm bên ngoài các cửa sổ làm việc. [Steam của Lowtown](https://store.steampowered.com/app/5425240/Lowtown/)
- Tài liệu *Cities: Skylines II* mô tả giới hạn đặt một bản cho công trình biểu tượng và cho phép dựng lại sau khi phá. Tài liệu *Anno 1800* mô tả bản xem trước vị trí, lưới và công trình, chưa phát sinh chi phí khi còn ở trạng thái bản xem trước. [Paradox về công trình biểu tượng](https://www.paradoxinteractive.com/games/cities-skylines-ii/features/zones-signature-buildings) · [Ubisoft về blueprint mode](https://news.ubisoft.com/en-us/article/6z7wAll2mXTdQtp79h2B2x/anno-1800-console-edition-4-tips-for-getting-started)

### Inferences

**Đất và tải.** Có 4 khu đưa vào bản thiết kế K1–K4. Mỗi khu có tối đa 8 ô xây liền ngang, hai vị trí dịch vụ riêng cho cảnh sát và quân đội, một vị trí cho nâng điện nước. Ban đầu K1 có 2 ô. Sau mỗi 30 phút học đủ mở thêm một ô tới 8 trong mỗi khu đã đủ mốc mở, tính lũy kế từ mốc của khu đó. Phần mặt đường đủ mốc ở các khu kế tiếp hiện thành đoạn đường/lô mờ trước khi mở, nên hết ô khu hiện tại vẫn có dấu tiến độ. K1 mở sẵn, K2 khả dụng sau 360p có phí mở 3 C, K3 sau 900p phí 6 C + 1 S, K4 sau 1800p phí 10 C + 2 S. K2–K4 trả thêm 1 C gói dự trữ đầu cùng giao dịch mở khu, chỉ bắt đầu hao khi khu có công trình đã vận hành. K1 nhận dự trữ đầu 72h một lần khi căn nhà đầu có người ở. Cổng thời lượng mở lô khác với giao dịch tiền, nên tổng thời gian học không giảm sau bất kỳ tổn thất nào.

- Công suất mỗi khu 4 cơ bản. Nâng tại chỗ 3 S tăng tới 6. Nâng tiếp +5 S tăng tới 8, tổng 8 S. Xây mới kiểm tra tổng tải thiết kế sau khi đặt với công suất khu đã lắp và còn nguyên. Công trình mất dịch vụ vẫn giữ lô, tránh xây đè vào đống đổ nát. Hai vị trí dịch vụ chiếm 0 ô xây và 0 điểm tải, tuy nhiên chốt có thể giảm hiệu quả khi khu thiếu dịch vụ theo luật phòng vệ. Nếu trạm mở rộng bị hỏng, giới hạn vận hành trở về 4. Tạm ngắt từng công trình đang chạy từ mới nhất tới cũ nhất đến khi nằm trong công suất. Phục hồi cấp tải đã mua khi trạm được sửa, không phát sinh giá mua trạm lần hai.
- Ô dưới đây tính theo chiều ngang. Giới hạn vật lý áp dụng chung. “1/khu” và “1/thành phố” là giới hạn số bản còn sở hữu kể cả khi hư hại. Hộ là sức chứa mô phỏng và làm phố sinh động, không tạo xu. Ghi chép mẫu nhà giá gốc để lần sửa không lệ thuộc bản cấu hình giá mới.

| ID | Công trình | Giá | Ô | Tải | Hộ | Mở ở phút đủ | Giới hạn riêng |
|---|---|---:|---:|---:|---:|---:|---|
| `home_tin_shack` | Lều mái tôn một gian | 1 C | 1 | 1 | 1 | 30 | Theo ô và tải |
| `home_plank_hut` | Chòi ván chắp vá | 1 C | 1 | 1 | 1 | 30 | Theo ô và tải |
| `home_extended_wood` | Nhà gỗ cơi nới | 2 C | 1 | 1 | 2 | 60 | Theo ô và tải |
| `home_alley_clump` | Cụm nhà hẻm mái thấp | 3 C | 2 | 2 | 4 | 90 | Theo ô và tải |
| `street_tree` | Cây và ghế ven đường | 1 C | 1 | 0 | 0 | 30 | Theo ô, trang trí |
| `street_lamps` | Cụm đèn đường thấp | 2 C | 1 | 0 | 0 | 60 | Theo ô, trang trí; phụ thuộc ánh sáng khu |
| `market_rooftops` | Chợ Mái Tôn | 10 C | 2 | 1 | 0 | 300 | 1/khu; thêm cảnh sinh hoạt; cần khu đã có nhà |
| `home_brick` | Nhà gạch cũ 2–3 tầng | 1 S | 1 | 2 | 3 | 60 | Theo ô và tải |
| `home_old_midrise` | Chung cư cũ 4 tầng | 2 S | 2 | 2 | 5 | 120 | Theo ô và tải |
| `home_rowhouses` | Dãy nhà phố có sân chung | 3 S | 2 | 2 | 6 | 180 | Theo ô và tải |
| `utility_substation` | Trạm nâng công suất 6 điểm | 3 S | 0 | 0 | 0 | 180 | Chiếm vị trí nâng tiện ích 1/khu, thay cơ bản |
| `utility_grid_upgrade` | Nâng trạm lên 8 điểm | 5 S thêm | 0 | 0 | 0 | 360 | Thay tại chỗ trạm 6; tổng phí 8 S |
| `civic_central_station` | Ga Trung Tâm | 10 S | 3 | 2 | 0 | 600 | 1/thành phố; tàu đến/rời theo cảnh, một cột mốc dân sự có hình dáng riêng; không thêm xu hay năng lực phòng vệ |
| `tower_residential` | Cao ốc dân cư kính | 1 G | 2 | 3 | 10 | 180 | Theo ô và tải |
| `tower_garden` | Cao ốc vườn tầng | 2 G | 2 | 3 | 11 | 360 | 1/khu |
| `tower_clock` | Tháp Đồng Hồ | 3 G | 2 | 3 | 12 | 540 | 1/thành phố |
| `tower_twin` | Tháp Đôi | 5 G | 3 | 4 | 16 | 900 | 1/thành phố |
| `tower_crown` | Tháp Vương Miện | 7 G | 3 | 4 | 18 | 1.260 | 1/thành phố |
| `landmark_dawn` | Tháp Bình Minh | 10 G | 4 | 4 | 0 | 1.800 | 1/thành phố; landmark chỉ trang trí, đèn nóc reo sáng ở cuối phiên; đặt được trong bất kỳ khu mở nào có 4 ô liền và 4 công suất trống |

**Dịch vụ và hàng tiêu hao.** Phần trị số hiệu quả phòng vệ, thiệt hại và hồi phục lấy từ ghi chú phòng vệ đã thống nhất. Giá và giới hạn liên kết danh mục như sau.

| ID | Mục | Giá | Vị trí hoặc giới hạn |
|---|---|---:|---|
| `utility_pack` | Một gói điện nước thêm 72h | 1 C | Tồn tối đa 144h/khu, mua được khi còn ≤ 72h |
| `defense_supply` | 1 kiện vật tư phòng vệ | 1 C | Tồn tối đa 3/khu, dùng khi sự kiện quân đội phù hợp |
| `police_post` | Đồn cảnh sát | 1 S | 1 vị trí cảnh sát/khu, K2 trở lên |
| `police_hq` | Nâng trụ sở cảnh sát | 3 S thêm | Nâng ngay vị trí đồn, K2 trở lên |
| `guard_outpost` | Chốt quân đội | 1 S | 1 vị trí quân đội/khu, K2 trở lên |
| `guard_barracks` | Nâng doanh trại | 2 S thêm | Nâng ngay vị trí chốt, K2 trở lên |
| `guard_command` | Nâng bộ chỉ huy nếu đưa vào bản đầu | 5 S thêm | Nâng ngay doanh trại, K3 trở lên |
| `move_structure` | Dời công trình được phép vào ô mới | 1 C | Kiểm tra công suất và vị trí; tổn hại đi cùng công trình |

- **10 C** mua Chợ Mái Tôn, hoặc lều tôn 1 C + nhà gỗ 2 C + cụm nhà hẻm 3 C + ba gói tiện ích 3 C + một kiện phòng vệ 1 C. Gói tiện ích trong giỏ là ngân sách mua dần, chịu giới hạn dự trữ mỗi thời điểm. Kiện vật tư chỉ có tác dụng khi đã có vùng phòng vệ phù hợp.
- **10 S** mua Ga Trung Tâm, hoặc chung cư 2 S + nhà gạch 1 S + đồn cảnh sát 1 S + chốt quân đội 1 S + nâng doanh trại 2 S + trạm nâng công suất 3 S. Ví dụ giỏ thứ hai giả định đang có K2 trở lên hợp lệ, còn ô, vị trí dịch vụ và tải. Phí mở khu và điện nước tính riêng. Với 10 C chỉ có thể xây thấp hơn và nuôi khu đã mở. Với 10 S có thể chọn chi cho chiều sâu đô thị và phòng vệ, hoặc một biểu tượng dân sự nhìn thấy được.
- **10 G** mua Tháp Bình Minh, hoặc Tháp Đôi 5 G + Tháp Đồng Hồ 3 G + cao ốc vườn 2 G, phân bổ qua ba khu 4 tải hoặc qua hai khu khi khu chứa hai trong số đó đã tăng công suất và đủ tải. Tháp 10 G có thân cao nổi bật trên dải thấp và điểm sáng khi hoàn tất phiên, vẫn thiên về danh dự và skyline. Cột mốc này không điều kiện hóa điện nước, phòng vệ hoặc khả năng hồi phục. Người chơi có thể xây nhỏ ở 1 G ngay trong K1, hoặc hòa trộn nhà thấp với tháp ở các nấc 2/3/5/7 G. Nếu còn đúng 4 ô liền và 4 tải, Tháp Bình Minh không đòi phí ngoài 10 G; nếu khu đầu đã lấp đầy, chọn lô ở khu khác hoặc dời nhà.
- Để giá đúng cả khi thành phố sụp, mỗi vật thể mua lưu quyền dựng lại theo `building_id` và giá ban đầu. Công trình phế tích vẫn chiếm ô. Nếu phá dỡ, nhận 0 xu. Quyền dựng lại mẫu vàng vẫn gắn với số bản đã mua, phục hồi theo mức của module thiệt hại bằng C/S. Một quyền vàng đánh dấu về một vật thể hoặc vị trí phế tích chứ không nhân thành nhiều tòa mỗi lần dọn ô. Khi tháo bỏ một bản vàng để làm lại tại vị trí khác, chỉ kích hoạt cùng quyền sau khi xác nhận chi phí dựng lại và chỗ đặt hợp lệ.

### Gaps

- Giá và kích thước là tham số V1 dùng thử. Kiểm tra bằng màn hình nhỏ và bản chạy nhiều ngày mới xác nhận được 10 G là cột mốc hấp dẫn, và 10 S đủ hấp dẫn khi so với giỏ nhiều công trình.

## Lịch học nào nuôi được thành phố và kho dự trữ tạo áp lực ra sao?

### Takeaway

Một khu ổn định tốn dài hạn khoảng 2,33 C/tuần. Giới hạn dự trữ 144 giờ tạo nhịp phải ghé lại thành phố, trong khi lịch 3 phiên 30 phút mỗi tuần vẫn mua được nhà đầu và tích cóp nếu duy trì một khu.

### Cited Findings

- Nhà phát triển *Cities: Skylines II* tính chi phí mở rộng ngay trên UI để người chơi cân nhắc khả năng duy trì vùng vừa mở. Các ô khởi đầu được miễn phần phí đất đó. [Paradox về chi phí duy trì đất](https://www.paradoxinteractive.com/games/cities-skylines-ii/news/tile-upkeep-explained)
- Ghi lần trước đã mô hình hóa một khu trong 14 ngày và thấy ngưỡng 48h khiến người học 3 × 30/tuần mất tiện ích ngày 7, trong khi một lần tặng đầu và gói 72h cho phép tích lũy dần. [Báo cáo trước](<D:/Application/Pito Project/PitoRealm/reports/Kinh tế thành phố PitoRealm.md>)

### Inferences

- Mỗi khu đang vận hành tự tiêu dự trữ theo thời gian thực. Gói 72h nối vào số dư khi còn ≤72h, tối đa 144h, từ chối mua vượt dung lượng thay vì mất một phần gói. Nút nạp thủ công dùng C dù còn nhiều S/G. Người chơi có thể bật tự nạp ngay sau **mỗi phiên trả thưởng thành công**. Khi bật, app xét các khu đang vận hành và có dự trữ ≤72h, nạp đúng một gói tổng cộng cho khu ít giờ nhất, nếu ví C đủ. Lần chi này cùng mã phiên là duy nhất, dùng tùy chọn mà người chơi đã đồng ý, ưu tiên khu có ít giờ nhất rồi ID khu; không chạy trong tác vụ nền vắng mặt và không tự đổi tiền. Khác với tăng tải, phí vận hành mỗi khu là cố định 1 C/72h trong cả ba mức tải 4/6/8. Có 60 C đổi từ 10 G thì tổng số gói có thể mua tương đương 180 ngày cho một khu, nhưng chỉ có thể trả trước 6 ngày, và app không trừ từng gói tiếp khi người chơi vắng. Người chơi có thể dùng tiền để dành bằng cách quay lại nạp thủ công, về lâu dài muốn mua thêm hoặc bù chi phí vẫn cần hoàn thành các phiên học.
- **Mô hình 28 ngày** đã tính từng ngày bằng JavaScript. Mọi ca đặt nhà vào D1, gói đầu bao ngày 1–3. Người chơi nạp thủ công lúc cạn vào D4, 7, 10, 13, 16, 19, 22, 25, 28. Thu nhập cùng ngày đến trước hạn nạp, chỉ khu K1 hoạt động, không phòng vệ, mua thêm nhà, đổi vàng hay chi khác. Người học bạc đổi một đồng bạc lúc không đủ tiền dự trữ và giữ bạc còn lại. Mỗi tuần lặp tương tự.

| Lịch theo tuần | Nhà đầu | D7 | D14 | D28 |
|---|---|---|---|---|
| D1/3/5 mỗi hôm 30p | lều 1 C | 0 C | 1 C | 2 C |
| D1–5 mỗi hôm 30p | lều 1 C | 2 C | 5 C | 10 C |
| D1/3/5 mỗi hôm 60p | nhà gạch 1 S | 1 S | 3 S | 6 S + 1 C |
| 30p ở D1/3/5 và 60p ở D2 | lều 1 C | 1 S | 2 S + 1 C | 4 S + 2 C |
| 30p ở D1/2/4/6 và 180p ở D1 | lều 1 C | 1 G + 1 C | 2 G + 3 C | 4 G + 6 C |

- Mỗi kỳ dài 28 ngày dùng chín gói trả phí và một gói đầu. Vật tư phòng vệ có thể tiêu thêm, theo số sự kiện chuẩn bị. Hai khu tốn 4,67 C/tuần tiền điện nước trung bình. Với ngân sách ví dụ thêm 1 C/tuần vật tư, cần khoảng 5,67 C/tuần trong dài hạn, nên lịch 5 × 30/tuần cần tăng số phiên, đổi S, hoặc trì hoãn mở hai khu. Chi mở K2 lúc đầu là 4 C gồm gói đầu. Người chơi có thể đạt mốc 360 phút nhưng chưa mở, vẫn duy trì một khu và chọn nâng công suất hoặc làm giàu hình dạng phố. Mốc khả dụng không kích hoạt nguy hiểm nếu khu chưa được mở theo luật phòng vệ.
- Mốc 10 G tối thiểu là mười phiên 180p. Một phiên dài/tuần đạt 10 G ở tuần 10 nếu giữ hết. Người học 3 × 60p/tuần ghi được 12 S trong 28 ngày nhưng chỉ giữ được 6 S + 1 C sau nhà đầu và duy trì một khu. Đây là lý do có nấc 1–3 S chứ không để toàn bộ đồ bạc chờ đến 10 S. Với 5 × 30p mỗi tuần, 10 C còn lại sau D28 đủ mua chợ, nhưng màn hình mua cần cho thấy khu chỉ còn hai ngày dự trữ tại cuối D28 của mô hình.

### Gaps

- Mô hình 28 ngày kiểm toán nguồn chi theo nhịp đã nêu. Thiệt hại, hỏng trạm, lịch đi học bị lệch giờ, đợt phòng vệ, mua thêm và chi phí hồi phục đưa vào scenario riêng theo phần phòng vệ. Khuyến nghị thử thực tế mốc mất dịch vụ sau 6 ngày không ghé, điều kiện mở khu K2, và xem người dùng lịch ngắn giữ hứng thú khi số dư về 0 như D7.
