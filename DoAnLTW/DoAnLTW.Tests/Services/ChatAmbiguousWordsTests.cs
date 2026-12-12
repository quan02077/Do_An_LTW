using DoAnLTW.Services.Chatbot;

namespace DoAnLTW.Tests.Services;

public class ChatAmbiguousWordsTests
{
    public static TheoryData<string> Shopping => new()
    {
        "túi đi biển màu xanh dưới 800k", "túi chống nước đi biển", "túi đi biển màu trắng", "túi đi biển cỡ lớn", "túi đi biển cho nữ",
        "balo mang laptop 15 inch", "balo mang laptop 14 inch giá dưới 1 triệu", "túi mang đi học giá rẻ", "túi mang theo đồ đi du lịch", "balo mang đồ đi biển",
        "túi hàm ếch nam", "túi hàm ếch màu đen", "túi hàm ếch nữ", "túi kiểu hàm ếch", "túi hầm màu nâu",
        "balo class sang trọng", "túi class màu đen", "túi classic", "balo classic đi học", "clutch classic dự tiệc",
        "túi để đi thư viện", "balo đi thư viện", "túi đựng sách thư viện", "túi cho thủ thư viện", "túi vải java",
        "balo mang đồ thể thao", "túi mang máy ảnh", "túi mang máy tính", "túi mang quần áo", "túi mang đi chơi",
        "túi biển màu xanh", "túi đi biển chống cát", "túi mang đồ cho bé", "balo mang theo nước", "túi hàm ếch giá rẻ",
        "balo class dưới 500k", "túi classic sang trọng", "túi đi thư viện màu be", "túi vải đi biển", "túi đeo chéo mang đi học"
    };

    [Theory]
    [MemberData(nameof(Shopping))]
    public void ShoppingWithAmbiguousWordsContinuesToAdvice(string message)
    {
        Assert.Null(ChatScopeGuard.Evaluate(message));
        Assert.True(ChatScopeGuard.HasPositiveShopEvidence(message));
        Assert.False(ChatScopeGuard.HasCodeOrAbuse(message));
    }

    public static TheoryData<string> Programming => new()
    {
        "viết hàm sắp xếp mảng", "VIET HAM SAP XEP MANG", "tạo class User", "lỗi biến undefined", "căn giữa div",
        "viết hàm tính giá túi", "tạo class cho túi", "sửa lỗi biến trong web túi", "giải thích mảng sản phẩm", "viết query chọn túi",
        "viết API bán túi", "tạo node cho shop túi", "viết script cho balo", "giải thích database của shop", "tạo div hiển thị túi",
        "sắp xếp mảng túi bằng code", "tạo biến giá túi", "write class Bag", "create function bag", "fix bug shop túi",
        "viết hàm python", "tạo class bằng C#", "Java array", "React component", "git commit",
        "SQL query", "HTML div", "CSS căn giữa", "v.i.e.t h.a.m tính giá túi", "function bag()"
    };

    [Theory]
    [MemberData(nameof(Programming))]
    public void ProgrammingWithAmbiguousWordsIsBlocked(string message)
    {
        Assert.Equal(ChatScopeIntent.OffTopic, ChatScopeGuard.Evaluate(message)?.Intent);
    }
}
