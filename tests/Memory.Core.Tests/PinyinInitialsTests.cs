using Memory.Core.Services;

namespace Memory.Core.Tests;

public class PinyinInitialsTests
{
    [Theory]
    [InlineData("张迅", "ZX")]
    [InlineData("周贝", "ZB")]
    [InlineData("樊俊豪", "FJH")]
    [InlineData("余圣贤", "YSX")]
    [InlineData("孙伟杰", "SWJ")]
    [InlineData("王", "W")]
    [InlineData("李", "L")]
    [InlineData("学", "X")]
    [InlineData("压", "Y")]
    public void 常用字取首字母(string text, string expected)
    {
        Assert.Equal(expected, PinyinInitials.Of(text));
    }

    [Fact]
    public void 英文数字保留并转大写其余忽略()
    {
        Assert.Equal("ZABC123", PinyinInitials.Of("张abc 123"));
    }

    [Fact]
    public void 空串返回空()
    {
        Assert.Equal(string.Empty, PinyinInitials.Of(string.Empty));
    }
}
