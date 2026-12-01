using MicroserviceStarter.Application.Products.Create;
using MicroserviceStarter.Domain.Products;
using Shouldly;
using Xunit;

namespace MicroserviceStarter.Application.UnitTests;

public class CreateProductCommandValidatorTests
{
    [Fact]
    public void ValidCommand_ShouldPass()
    {
        var validator = new CreateProductCommandValidator();
        var command = new CreateProductCommand("SKU-1", "Widget", "Desc", 9.99m, Currency.USD, 10);

        validator.Validate(command).IsValid.ShouldBeTrue();
    }

    [Fact]
    public void EmptySku_ShouldFail()
    {
        var validator = new CreateProductCommandValidator();
        var command = new CreateProductCommand(string.Empty, "Widget", null, 9.99m, Currency.USD, 10);

        validator.Validate(command).IsValid.ShouldBeFalse();
    }

    [Fact]
    public void NegativePrice_ShouldFail()
    {
        var validator = new CreateProductCommandValidator();
        var command = new CreateProductCommand("SKU-1", "Widget", null, -1m, Currency.USD, 10);

        validator.Validate(command).IsValid.ShouldBeFalse();
    }
}
