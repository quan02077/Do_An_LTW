using DoAnLTW.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace DoAnLTW.Tests.Controllers;

public class ModelBindingMessagesTests
{
    [Fact]
    public void Default_english_binding_messages_are_replaced_with_vietnamese()
    {
        var options = new MvcOptions();
        VietnameseModelBindingMessages.Apply(options);
        var p = options.ModelBindingMessageProvider;

        Assert.Equal("Giá trị 'abc' không hợp lệ cho Ngày hẹn giao.", p.AttemptedValueIsInvalidAccessor("abc", "Ngày hẹn giao"));
        Assert.Equal("Số lượng phải là một số.", p.ValueMustBeANumberAccessor("Số lượng"));
        Assert.Equal("Giá trị 'x' không hợp lệ.", p.ValueIsInvalidAccessor("x"));
        Assert.Equal("Vui lòng nhập Mã.", p.MissingBindRequiredValueAccessor("Mã"));
        Assert.Equal("Nội dung yêu cầu không được để trống.", p.MissingRequestBodyRequiredValueAccessor());

        var all = new[]
        {
            p.NonPropertyAttemptedValueIsInvalidAccessor("a"), p.NonPropertyUnknownValueIsInvalidAccessor(),
            p.NonPropertyValueMustBeANumberAccessor(), p.UnknownValueIsInvalidAccessor("f"),
            p.ValueMustNotBeNullAccessor("f"), p.MissingKeyOrValueAccessor()
        };
        Assert.All(all, m => Assert.DoesNotContain("The ", m));
    }
}
