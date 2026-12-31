using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Moq;
using Orders.Backend.Data;
using Orders.Backend.Repositories.Interfaces;
using Orders.Shared.Entities;
using Orders.Shared.Enums;
using System.Security.Claims;

namespace Orders.Tests.Helpers
{
    internal static class TestData
    {
        public const string Owner = "owner@test.com";
        public const string Stranger = "stranger@test.com";
        public const string Admin = "admin@test.com";

        public static DbContextOptions<DataContext> NewOptions() =>
            new DbContextOptionsBuilder<DataContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;

        // Owner tiene un pedido (Id 1) y una línea de carrito (Id 1) del producto 1.
        public static DbContextOptions<DataContext> Seed()
        {
            var options = NewOptions();
            using var context = new DataContext(options);

            var city = new City { Name = "Ciudad", State = new State { Name = "Estado", Country = new Country { Name = "País" } } };
            var owner = NewUser(Owner, UserType.User, city);
            var product = new Product { Id = 1, Name = "Producto", Description = "Producto", Price = 100M, Stock = 10 };

            context.Users.AddRange(owner, NewUser(Stranger, UserType.User, city), NewUser(Admin, UserType.Admin, city));
            context.Products.Add(product);
            context.TemporalOrders.Add(new TemporalOrder { Id = 1, User = owner, Product = product, Quantity = 2 });
            context.Orders.Add(new Order
            {
                Id = 1,
                User = owner,
                Date = DateTime.UtcNow,
                OrderStatus = OrderStatus.New,
                OrderDetails = new List<OrderDetail> { new() { Product = product, Quantity = 3 } }
            });
            context.SaveChanges();
            return options;
        }

        public static Mock<IUsersRepository> Users(DataContext context)
        {
            var mock = new Mock<IUsersRepository>();
            mock.Setup(x => x.GetUserAsync(It.IsAny<string>()))
                .ReturnsAsync((string email) => context.Users.FirstOrDefault(u => u.Email == email)!);
            mock.Setup(x => x.IsUserInRoleAsync(It.IsAny<User>(), It.IsAny<string>()))
                .ReturnsAsync((User user, string role) => user.UserType.ToString() == role);
            return mock;
        }

        public static T As<T>(this T controller, string? email = null, string? role = null) where T : ControllerBase
        {
            var claims = new List<Claim>();
            if (email != null) claims.Add(new Claim(ClaimTypes.Name, email));
            if (role != null) claims.Add(new Claim(ClaimTypes.Role, role));
            var identity = new ClaimsIdentity(claims, email == null ? null : "test");
            controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) }
            };
            return controller;
        }

        private static User NewUser(string email, UserType type, City city) => new()
        {
            Email = email,
            UserName = email,
            Document = "1",
            FirstName = "Nombre",
            LastName = "Apellido",
            Address = "Calle",
            UserType = type,
            City = city
        };
    }
}
