# Ma trận rà soát validate

Trạng thái: rà soát ưu tiên theo rủi ro ngày 13/12/2026. Bảng ghi các luồng đã kiểm tra trực tiếp; chưa phải kiểm kê toàn bộ endpoint.

| Form/endpoint | Trường | Luật server | Luật client | Test |
|---|---|---|---|---|
| POST /Addresses/Add | Nhan, TenNguoiNhan, Sdt, DiaChi, TinhThanh | Nhãn thuộc danh sách; tên và địa chỉ không rỗng/khoảng trắng, độ dài 100/255; SĐT 10 số bắt đầu 0; tỉnh tối đa 100, không chỉ khoảng trắng; lọc theo khách, tối đa 10 địa chỉ | required, maxlength, type tel, pattern SĐT, thông báo gắn trường | AddressBookTests, gồm WhitespaceFieldsAreRejectedBeforeWriting |
| POST /Addresses/Update | id và các trường địa chỉ | Cùng luật Add; id phải thuộc khách hiện tại, không có trả 404 | Chưa có form sửa trên trang Index | AddressBookTests.LimitIsTen_AndOtherCustomerCannotTouchAddress |
| POST /Orders/Checkout | CheckoutViewModel | ModelState và OrderService kiểm tra giỏ, giá, mã giảm, tồn kho, sở hữu khách; antiforgery | Razor checkout có validation | OrderTests, GiftOrderTests, PromotionLimitTests |
| POST /CustomDesign/Create | CustomDesignInput, ảnh | ModelState; file qua ReferenceImageStorage; customer từ session; rate limit | Form Create | CustomDesignTests |
| POST /Admin/ShippingFee/Save | ShippingZoneEditModel | Required, độ dài, phí và ngưỡng có trần; role Admin, antiforgery | Razor Index | ShippingFeeTests |

## Còn cần rà soát

Các POST/API khác trong Controllers và Areas/Admin chưa được xác minh toàn diện theo từng trường và chưa có kiểm thử HTTP cho mọi trường hợp biên. Cần tiếp tục từ các luồng tài khoản, webhook, upload, admin sản phẩm và khuyến mãi.
