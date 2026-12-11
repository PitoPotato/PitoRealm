# Triển khai và kiểm thử PitoRealm

## Dải thành phố Windows nên vận hành thế nào?

### Takeaway

WPF/C# + SQLite là một cấu hình triển khai hợp lý cho bản Windows đầu. Tách cảnh pixel nhận thao tác xuyên qua và cửa sổ điều khiển có hỗ trợ bàn phím. Thành phố là một bề mặt quan sát, còn ví, xây dựng, phòng vệ và nhật ký chỉ mở khi người dùng yêu cầu.

### Cited Findings

- WPF hỗ trợ cửa sổ không viền trong suốt bằng `AllowsTransparency` với `WindowStyle=None`. Windows cho sự kiện chuột đi qua cửa sổ layered có `WS_EX_TRANSPARENT`. `WS_EX_NOACTIVATE` dành cho bề mặt không nhận focus, nên phần điều khiển bằng bàn phím cần cửa sổ có thể kích hoạt riêng. [WPF AllowsTransparency](https://learn.microsoft.com/dotnet/api/system.windows.window.allowstransparency) · [WPF Window](https://learn.microsoft.com/dotnet/desktop/wpf/windows/) · [Win32 layered windows](https://learn.microsoft.com/windows/win32/winmsg/window-features#layered-windows) · [Extended Window Styles](https://learn.microsoft.com/windows/win32/winmsg/extended-window-styles)
- `MONITORINFO.rcWork` báo vùng làm việc của từng màn hình bằng hệ tọa độ desktop ảo, có thể âm. `WM_DPICHANGED` báo màn hình hoặc DPI thay đổi và cung cấp vùng đề xuất. WPF có chế độ bitmap `NearestNeighbor`. [MONITORINFO](https://learn.microsoft.com/windows/win32/api/winuser/ns-winuser-monitorinfo) · [WM_DPICHANGED](https://learn.microsoft.com/windows/win32/hidpi/wm-dpichanged) · [BitmapScalingMode](https://learn.microsoft.com/dotnet/api/system.windows.media.bitmapscalingmode)
- Nút thực hiện thao tác cần dùng được trong thứ tự Tab, kích hoạt bằng bàn phím. [WPF keyboard focus](https://learn.microsoft.com/accessibility-tools-docs/items/wpf/button_iskeyboardfocusable)

### Inferences

- Dải phố dạng side view, mặc định khoảng 960 × 80 DIP hoặc 75% chiều rộng vùng làm việc nếu nhỏ hơn. Neo vào đáy `rcWork` với biên 4 DIP, không đặt giả định taskbar cao cố định. Mốc MVP đề xuất nhà đồng khoảng 16 DIP, nhà bạc khoảng 26 DIP và phần nhô cao của cao ốc khoảng 54–70 DIP. Trên màn hình hẹp, giữ chiều cao và cắt phố thành khung theo khu. Tập trung hiển thị khu đang xem, tóm tắt vị trí khu khác trong bảng tổng hợp. Hai chỉ báo dọc riêng cho tổng giờ học và tình trạng hiện tại. Đường/lô đã mở vẫn hiện dưới phố tắt đèn, tầng nhà bạc, nóc cao ốc và hình dạng phế tích vẫn phân biệt được bằng silhouette.
- Canvas cảnh hoàn toàn click-through, không giành focus. Nút nhỏ có nhãn truy cập và menu khay mở bảng WPF thường để người dùng thay đổi mốc, xem ví, mua, sửa, hoặc điều phối. Tuyến bàn phím độc lập qua cửa sổ chính/khay, dùng control WPF chuẩn, tên UI Automation và thứ tự Tab, hỗ trợ Esc đóng bảng. Neo theo màn hình của người dùng, cập nhật khi thay đổi màn hình, display scale hoặc work area. Có lựa chọn ẩn dải trong khi timer vẫn chạy. Cảnh để yên khi đang học, chủ yếu timer, badge trạng thái có biểu tượng và nhãn rõ ràng. Âm kết thúc là tuỳ chọn, cảnh báo và kết quả lưu vào nhật ký. Mô phỏng chạy cả khi dải ẩn, không phụ thuộc việc vẽ từng khung hình.
- Giữ `Clock`, `SessionService`, `Wallet`, `CitySimulation` và `Catalog` độc lập khỏi WPF để test bằng đồng hồ giả. Giao tiếp UI bằng snapshot sau lần ghi thành công, không tính lại số xu theo animation. Catalog có `revision` và `item_id` ổn định. Tên/giá tiếng Việt nằm trong dữ liệu chứ không quyết định logic.

### Gaps

- Chưa kiểm tra trình diễn trên Windows/DPI thực hoặc ảnh hưởng đến CPU. Kích thước dải, hành vi taskbar tự ẩn, đa màn hình, cửa sổ toàn màn hình và chế độ tương phản cao là điều kiện QA.

## Đồng hồ học, ví và bản lưu hoạt động thế nào?

### Takeaway

Dùng thời lượng hệ thống đang thức để xác nhận phiên và dùng UTC cho phố. Mỗi hành động thay đổi tài nguyên có khóa thao tác và giao dịch ghi nguyên tử. Xu chỉ có đúng một nguồn phát hành, mỗi phiên hợp lệ cho đúng một đồng của cấp đã khóa.

### Cited Findings

- `QueryUnbiasedInterruptTime` trả thời gian hệ thống thức theo đơn vị 100 ns, bắt đầu từ khi khởi động máy. Bộ đếm bỏ qua sleep/hibernate và độc lập với chỉnh giờ hệ thống. [Microsoft về QueryUnbiasedInterruptTime](https://learn.microsoft.com/windows/win32/api/realtimeapiset/nf-realtimeapiset-queryunbiasedinterrupttime)
- SQLite gom nhiều thay đổi trong một transaction nguyên tử và chỉ có một giao dịch ghi tại một thời điểm. FK trong SQLite cần bật trên từng kết nối. Unique partial index có thể khóa việc tồn tại song song hai phiên `running`. [Microsoft.Data.Sqlite transactions](https://learn.microsoft.com/dotnet/standard/data/sqlite/transactions) · [SQLite foreign keys](https://sqlite.org/foreignkeys.html) · [SQLite unique partial indexes](https://sqlite.org/partialindex.html#unique_partial_indexes)

### Inferences

- Quyết định đề xuất cho bản đầu. Người dùng khóa 30/60/180 phút, `target_ms` bất biến, rồi bắt đầu. Alt+Tab, đọc giấy, giấu overlay và khóa màn hình trong lúc Windows vẫn thức đều tính. Sleep/hibernate tự đóng băng phần đếm vì không có thời gian thức cộng thêm, phiên tiếp tục khi thức lại nếu tiến trình chạy còn tồn tại. Hủy giữa chừng, chọn `Thoát ứng dụng`, tắt máy hoặc crash trước khi commit thì phiên kết thúc `cancelled` hay `interrupted` và nhận 0. Nút `X` của bảng chỉ giấu bảng. Nếu crash sau commit và trước thông báo, mở lại đã có xu và có mục hoàn thành trong lịch sử. Đây là chọn lựa local-first rõ ràng nhằm tránh mint khi tiến trình đã tắt, đồng thời chấp nhận phiên chưa commit mất khi máy lỗi. UI giải thích ở hộp xác nhận khi thoát thật. Dùng các trạng thái `running`, `completed`, `cancelled`, `interrupted`; chỉ cộng giờ học khi `completed`. Mỗi phiên dựa vào bộ đếm sống trong cùng một tiến trình, `utc_started_at` dùng lịch sử chứ không xác nhận thời lượng.
- Giữa hủy và đạt ngưỡng, lấy mẫu bộ đếm đúng lúc chấp nhận yêu cầu hủy. `< target` hủy và 0 xu, `>= target` lưu hoàn thành, dù timer vẽ vẫn hiện `00:01`. Nhịp màn hình chỉ hiển thị `ceil(remaining / 1s)`; dịch vụ tự ghi khi đạt ngưỡng, không cần nhấn nhận. `C/ B/ V` là ba số nguyên độc lập. Khi đổi, preview mất/nhận số lượng rõ ràng trước xác nhận. Gửi khóa mới chỉ cho ý định mới, retry cùng khóa trả kết quả đã lưu. Không cho giá trị âm, số lẻ, vay, tự đổi xu, hay thanh lý vật phẩm thành xu. Giao dịch tự nạp chỉ trừ đồng đang có sau khi cấp thưởng, đúng một lần tổng cộng cho phiên vừa hoàn thành và chỉ khi người chơi bật. Nên chọn khu đang hoạt động có `reserve_until_utc` thấp nhất trong số khu còn tối đa 24h, trạm còn hoạt động, hòa thì ưu tiên khu có thứ tự nhỏ hơn. Nếu không có xu đồng hoặc không có khu hợp lệ, giữ nguyên. Mua tay vẫn được và giới hạn dự trữ 144h tính từ hiện tại.

| Bảng | Trường đủ để triển khai |
|---|---|
| `profile`, `wallet` | `profile_id`, `rules_version`, `completed_focus_ms`, `simulated_until_utc`, `starter_grant_used`, `seed`, `event_seq`, `next_notice_at`, `auto_topup`, ba cột `balance_c`, `balance_s`, `balance_g` có `CHECK >= 0` |
| `focus_session` | `id`, `preset_minutes`, `state`, `started_at_utc`, `finished_at_utc`, `elapsed_awake_ms`, `reward_currency`, `runner_id`. Unique partial index `(profile_id) WHERE state = 'running'` |
| `operation` | `operation_id` duy nhất, `kind`, `source_ref`, `c_delta`, `s_delta`, `g_delta`, `effective_at_utc`, `result`. Phiên dùng `focus:<id>`; nạp tự động dùng `autopack:<session_id>` và tham chiếu một khu |
| `district`, `building`, `occupancy` | Khu có `district_id`, `state`, `reserve_until_utc`, `capacity`, `service_failure_mask`, `outage_cycle_id`, `outage_start_utc`, `outage_stage`, số suất tiếp tế và vai trò chuyên dụng. Công trình có `building_id`, `catalog_id`, `district_id`, `condition`, `build_at_utc`. `occupancy` khóa `UNIQUE(district_id, slot_kind, slot_index)` cho từng vị trí thật kể cả công trình nhiều lô |
| `blueprint_unlock`, `city_event` | `UNIQUE(profile_id, blueprint_id)` giữ mẫu đã mua. Sự kiện giữ `event_id`, thứ tự, `rules_version`, loại/sức ép/khu, `warn_at_utc`, `resolve_at_utc`, `status`, `outcome`. Tối đa một cảnh báo mở, bảo vệ bởi unique partial index |

- Mỗi write command thực hiện qua một dispatcher và một transaction SQLite ngắn. Trong transaction kiểm trạng thái, số dư, các ô trống, `city_event` và `operation` đã tồn tại, commit cả thay đổi lẫn nhật ký. `complete` ghi phiên, xu, lô và phần tự nạp hợp lệ cùng nhau. `purchase` trả đúng mệnh giá và chiếm mọi lô trước khi commit. `convert` trừ cấp trên và cộng cấp dưới cùng lần ghi. `repair`, `rebuild`, `apply_event` ghi kết quả và chi phí riêng biệt cùng thay đổi công trình. Rollback khi hỏng hoặc không đủ giá. Nếu di chuyển miễn phí thì lô nguồn và đích được đổi cùng transaction, không làm sinh thêm bản sao. Sử dụng số nguyên cho thời lượng và số xu. Sau lỗi DB, mở lại dùng bản ghi giao dịch để xác định kết quả thay vì thử cộng lần nữa.

### Gaps

- Timer xác minh thời lượng theo luật của trò chơi. Việc học thực tế do người dùng tự xác nhận. Bản local-first không có đồng hồ mạng để phân biệt chắc chắn thay đổi UTC trong lúc đóng ứng dụng với một quãng nghỉ thật. Đây là giới hạn của dữ liệu lưu cục bộ.

## Thành phố tiến thời gian, chịu hư hại và phục hồi ra sao?

### Takeaway

Lưu và phát lại các mốc đã lên lịch, theo thứ tự thời gian và khóa duy nhất. Hết dự trữ và sự kiện là các nguồn hư hại riêng, cùng dùng trạng thái `intact → damaged → ruined`. Công trình hạ tầng có đường sửa trước khi khôi phục dịch vụ và nhà ở.

### Cited Findings

- Giao dịch nguyên tử và khóa duy nhất ở trên áp dụng tương tự cho cập nhật lịch, trạng thái sự kiện và hạ tầng. [SQLite transaction](https://sqlite.org/lang_transaction.html) · [SQLite partial indexes](https://sqlite.org/partialindex.html)

### Inferences

- Mỗi lần mở app, thức dậy hoặc gửi lệnh, xác định mục tiêu `max(simulated_until_utc, utc_now)` để không kéo mô phỏng ngược. Mỗi lần xử lý đi tới **mốc kế tiếp có ý nghĩa** trong tập hết hạn dự trữ, cảnh báo, sự kiện đến hạn, 48h và 168h thiếu dịch vụ. Giữ mốc dạng UTC epoch milliseconds để DST/đổi múi giờ không gây trùng. Không quét theo frame hay từng giây. Sau từng batch commit checkpoint và các bước đã xảy ra cùng nhau. Thay đổi thời gian hệ thống là biến cố của đồng hồ mô phỏng, không là công cụ nhận thưởng học. RNG sinh gói cảnh báo một lần rồi lưu `seed`/sequence hoặc kết quả đã chốt. Khi trở lại xử lý duy nhất sự kiện đã báo và đã tới hạn. Sự kiện kế tiếp được báo theo nhịp bình thường từ lúc app có thể hiện cảnh báo. Khoảng đóng app không sinh một hàng dài cuộc tấn công vô hình. Nếu khu đã đóng do phế tích trước giờ đến thì sự kiện chuyển `skipped`, không trừ tiếp tế.
- Dự trữ chung mua 72h từ `max(expiry, now)`, chỉ cho phép nếu kết quả ≤ `now + 144h`, hết hạn khi `time >= reserve_until_utc`. Bảo vệ mốc tặng một lần bằng cờ `starter_grant_used` và cùng transaction lúc xây nhà đầu khu 1. Khu 2+ chỉ kích hoạt sau khi mua gói đầu, kế hoạch mở rộng không thu tiền định kỳ. Gói dịch vụ dùng thời gian UTC cố định trong khu hoạt động. Mất riêng một dịch vụ do trạm hư hại không gia hạn dự trữ. Nếu dự trữ hết hoặc trạm cần thiết hỏng, gắn `outage_cycle_id` khi bắt đầu, mốc báo trước 24h theo hạn gói. Khôi phục đủ điện *và* nước đóng chu kỳ, còn trục trặc một dịch vụ thì tiếp tục cùng chu kỳ. Hai ngưỡng `outage:<cycle_id>:48h` và `outage:<cycle_id>:168h` được áp dụng một lần. Công trình tiến tối đa một bậc trong mỗi tác động của sự kiện riêng, giai đoạn thiếu dịch vụ đi theo toàn bộ quãng liên tục đã định. `ruined` giữ lô, lịch sử học và quyền mẫu, làm tắt tác dụng hạ tầng/mật độ/phòng vệ. Khi khu chỉ còn phế tích hoặc không còn cư dân do bỏ hoang, `Dormant` dừng phí, không tự nạp và không nhận sự kiện mới.
- Thứ tự phải cố định tại cùng một thời điểm. Trước điểm `t` xử lý toàn bộ mốc cũ bằng đồng và trạng thái cũ. Tại `t`, nếu có phiên đủ giờ thì ghi thưởng và tự nạp tùy chọn. Sau đó tính tình trạng dịch vụ từ dự trữ và trạm, áp các mốc suy tàn đến hạn, giải quyết sự kiện đã báo, cập nhật lại dịch vụ sau hư hại trạm và kết thúc bằng lệnh thủ công đến tại `t`. Nhờ vậy thu nhập mới không trả ngược sự kiện đã xảy ra. Người chơi cần tích vật tư trước mốc tấn công. `event:<id>:resolve` ghi lực phòng thủ, vật tư tiêu, danh sách mục tiêu, trạng thái trước/sau và kết quả. Kiểm tra `status=warned` và khóa trước khi tiêu kho. Tác động tại cùng một giờ có thứ tự nghiệp vụ ổn định, danh sách đồng mức sắp theo `district_id`, `building_id` để mở lại không thay kết quả.
- Phục hồi theo thứ tự **sửa trạm → nạp dự trữ nếu đã cạn → sửa nhà → có người ở và hoạt động lại**. Trạm điện/nước hỏng hoặc đổ luôn có thể sửa bằng đúng vật tư dù khu đang mất dịch vụ, đây là bước thiết yếu để tránh bế tắc. Với khu `Dormant`, cho người chơi mua gói phục hồi thủ công sau khi trạm hoạt động, chuyển `Recovering` dù chưa có nhà lành. Nhà dân có thể sửa khi cả hai dịch vụ đã cấp. Khu chuyển `Active` sau nhà đầu tiên hồi phục; nếu quá 72h vẫn không có nhà ở thì trở lại `Dormant` khi gói hết, giữ nền và mẫu. Theo phương án chi phí phòng vệ đề xuất, công trình `damaged` sửa 1 đồng, phế tích nhà đồng 2 đồng, nhà bạc hoặc hạ tầng bạc 1 bạc, cao ốc 1 bạc + 2 đồng và quyền đã lưu. Kiểm toán trạng thái và giá cùng giao dịch. Không tạo nợ hoặc rút vàng để bắt đầu sửa. Luôn cho bắt đầu phiên học kiếm xu dù toàn phố mất điện. Khu bị đổ không tạo lại phần tặng 72h. Không cho nạp/sửa bằng `cancel` trong cùng transaction đã thất bại.

| Kiểm thử tái lập với đồng hồ giả và seed cố định | Kết quả cần khóa |
|---|---|
| 29:59 rồi hủy, 30:00 tick đúng lúc hủy, lặp cùng `operation_id` | 0, 1 đồng, lặp vẫn 1 đồng. Kiểm tương tự 60/180 |
| Học 15p, sleep 5h rồi học 15p, hoặc đổi UTC tiến 24h giữa phiên | Hoàn thành tại tổng 30p thức. Đổi UTC không làm xong phiên |
| Giấu bảng, Alt+Tab, kill app tại phút 29, crash sau commit | Giấu/Alt+Tab vẫn chạy. Restart phiên bị gián đoạn 0; sau commit giữ 1 |
| Đồng chỉ đủ một lều, bấm mua hai lần đồng thời | Chính xác một lều và ví 0. Lô đã chiếm không tạo công trình đôi |
| Đổi 1 vàng thành 3 bạc rồi 1 bạc thành 2 đồng, thử đổi lên | Bạc 2, đồng 2, vàng 0. Giao dịch chiều lên không thay số dư |
| Hai khu gần cạn cùng lúc, bật tự nạp, có một đồng rồi hoàn thành phiên 60p | Nạp đúng khu ưu tiên một lần, không tự đổi bạc. Gói nào vượt 144h từ chối mua và không trừ xu |
| Hết gói ở T, mở lại T+48h hai lần, sau đó T+168h. Khu còn lịch raid | Mỗi ngưỡng chỉ áp một lần, phế tích dừng tiền; sự kiện đã báo xử lý một lần nếu khu còn hợp lệ và không dồn thêm khi quay lại |
| Mất điện do trạm hỏng, ví có đồng, reserve còn 30h. Hai lần repair cùng ID | Sửa được trạm khi điện tắt, phí một lần, 30h dự trữ còn lại không bị reset |
| Thành phố phế tích và ví rỗng | Học lại đúng mốc, sửa trạm, mua gói và dựng một căn. Không tái tặng 72h hoặc tạo nợ; vẫn giữ giờ học và mẫu đã mua |
| Windows 100/150/200%, hai màn hình, taskbar thay work area, dùng Narrator | Dải không chiếm viền ngoài work area, game không cướp focus, click xuyên, có đường mở bảng/chọn nút bằng bàn phím |

- Triển khai theo thứ tự. Khóa timer, ba ví, giao dịch và dải click-through trước. Ghép catalog, footprint, lô, điện nước, tắt/sửa bằng thời gian giả sau. Sau cùng bật khu 2, cảnh báo, cảnh sát/quân đội và kho tiếp tế, chạy lại toàn bộ kịch bản đóng app và hai mốc suy tàn. Giữ logic hạ tầng thật trong bản có sự kiện đầu tiên để kết quả đập trạm có thể nhìn thấy và sửa được.

### Gaps

- Các ngưỡng, chiều cao, chế độ auto và phí phục hồi là mặc định thiết kế để playtest. Nghiên cứu xác minh năng lực Windows/SQLite, chưa đo thời lượng pin hoặc xác minh cảm giác người chơi.
