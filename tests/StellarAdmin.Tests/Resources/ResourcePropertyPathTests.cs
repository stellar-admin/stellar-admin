using System.Linq.Expressions;
using StellarAdmin.Resources;

namespace StellarAdmin.Tests.Resources;

public class ResourcePropertyPathTests
{
    [Test]
    public async Task CompileGetter_Generic_ReadsReferenceAndValueTypeProperties()
    {
        // Arrange
        var nameProperty = typeof(Order).GetProperty(nameof(Order.Name))!;
        var idProperty = typeof(Order).GetProperty(nameof(Order.Id))!;
        var getName = ResourcePropertyPath.CompileGetter<Order>(nameProperty);
        var getId = ResourcePropertyPath.CompileGetter<Order>(idProperty);
        var order = new Order { Id = 42, Name = "Widget" };

        // Act
        var name = getName(order);
        var id = getId(order);

        // Assert
        await Assert.That(name).IsEqualTo("Widget");
        await Assert.That(id).IsEqualTo(42);
    }

    [Test]
    public async Task CompileGetter_NestedPath_ReturnsValueOrNullWhenIntermediateIsNull()
    {
        // Arrange
        Expression<Func<Order, string?>> expression = order => order.Customer!.Address!.City;
        var properties = ResourcePropertyPath.GetProperties(expression)!;
        var getter = ResourcePropertyPath.CompileGetter(typeof(Order), properties);
        var populated = new Order
        {
            Customer = new Customer { Address = new Address { City = "Cape Town" } },
        };
        var missingAddress = new Order { Customer = new Customer { Address = null } };
        var missingCustomer = new Order { Customer = null };

        // Act & Assert
        await Assert.That(getter(populated)).IsEqualTo("Cape Town");
        await Assert.That(getter(missingAddress)).IsNull();
        await Assert.That(getter(missingCustomer)).IsNull();
        await Assert.That(getter(null!)).IsNull();
    }

    [Test]
    public async Task CompileGetter_NullableStructIntermediate_ReturnsValueOrNullWhenEmpty()
    {
        // Arrange
        Expression<Func<Order, int>> expression = order => order.Coordinates!.Value.X;
        var properties = new[]
        {
            typeof(Order).GetProperty(nameof(Order.Coordinates))!,
            typeof(Coordinates).GetProperty(nameof(Coordinates.X))!,
        };
        var getter = ResourcePropertyPath.CompileGetter(typeof(Order), properties);
        var withCoords = new Order { Coordinates = new Coordinates(7, 9) };
        var withoutCoords = new Order { Coordinates = null };

        // Act & Assert
        await Assert.That(getter(withCoords)).IsEqualTo(7);
        await Assert.That(getter(withoutCoords)).IsNull();
    }

    [Test]
    public async Task CompileGetter_EmptyPath_ReturnsModel()
    {
        // Arrange
        var getter = ResourcePropertyPath.CompileGetter(typeof(Order), []);
        var order = new Order { Id = 1 };

        // Act
        var result = getter(order);

        // Assert
        await Assert.That(result).IsSameReferenceAs(order);
    }

    private sealed class Order
    {
        public int Id { get; set; }

        public string? Name { get; set; }

        public Customer? Customer { get; set; }

        public Coordinates? Coordinates { get; set; }
    }

    private sealed class Customer
    {
        public Address? Address { get; set; }
    }

    private sealed class Address
    {
        public string? City { get; set; }
    }

    private readonly record struct Coordinates(int X, int Y);
}
