using Microsoft.EntityFrameworkCore;
using Orders.Backend.Data;
using Orders.Backend.Helpers;
using Orders.Backend.Repositories.Implementations;
using Orders.Shared.DTOs;
using Orders.Shared.Entities;
using Orders.Shared.Enums;
using Orders.Tests.Helpers;
using System.ComponentModel.DataAnnotations;

namespace Orders.Tests.Processing
{
    [TestClass]
    public class OrderProcessingTests
    {
        private DbContextOptions<DataContext> _options = null!;

        [TestInitialize]
        public void Setup() => _options = TestData.Seed();

        private DataContext NewContext() => new(_options);

        private OrdersRepository Repository(DataContext context) => new(context, TestData.Users(context).Object);

        private async Task<bool> ChangeStatusAsync(OrderStatus status, string email = TestData.Admin)
        {
            using var context = NewContext();
            return (await Repository(context).UpdateFullAsync(email, new OrderDTO { Id = 1, OrderStatus = status })).WasSuccess;
        }

        [TestMethod]
        public async Task Process_CreatesOrderDiscountsStockAndEmptiesCart()
        {
            using var context = NewContext();

            var response = await new OrdersHelper(context).ProcessOrderAsync(TestData.Owner, "nota");

            Assert.IsTrue(response.WasSuccess, response.Message);
            using var check = NewContext();
            Assert.AreEqual(2, check.Orders.Count());
            Assert.AreEqual(8F, check.Products.Single().Stock);
            Assert.AreEqual(0, check.TemporalOrders.Count());
            Assert.AreEqual(100M, check.OrderDetails.OrderByDescending(x => x.Id).First().Price);
        }

        [TestMethod]
        public async Task Process_EmptyCart_Fails()
        {
            using var context = NewContext();

            var response = await new OrdersHelper(context).ProcessOrderAsync(TestData.Stranger, "");

            Assert.IsFalse(response.WasSuccess);
            Assert.AreEqual(1, context.Orders.Count());
        }

        [TestMethod]
        public async Task Process_RepeatedLinesExceedingStock_ChangesNothing()
        {
            using (var context = NewContext())
            {
                var line = context.TemporalOrders.Include(x => x.User).Single();
                line.Quantity = 6;
                context.TemporalOrders.Add(new TemporalOrder { User = line.User, ProductId = 1, Quantity = 6 });
                context.SaveChanges();
            }

            using var processing = NewContext();
            var response = await new OrdersHelper(processing).ProcessOrderAsync(TestData.Owner, "");

            Assert.IsFalse(response.WasSuccess);
            using var check = NewContext();
            Assert.AreEqual(10F, check.Products.Single().Stock);
            Assert.AreEqual(2, check.TemporalOrders.Count());
            Assert.AreEqual(1, check.Orders.Count());
        }

        [TestMethod]
        public async Task Process_StockChangedMeanwhile_FailsAndKeepsCart()
        {
            using var context = NewContext();
            _ = context.Products.Single(); // queda leído con stock 10

            using (var other = NewContext())
            {
                other.Products.Single().Stock = 1;
                other.SaveChanges();
            }

            var response = await new OrdersHelper(context).ProcessOrderAsync(TestData.Owner, "");

            Assert.IsFalse(response.WasSuccess);
            using var check = NewContext();
            Assert.AreEqual(1F, check.Products.Single().Stock);
            Assert.AreEqual(1, check.TemporalOrders.Count());
            // Que no quede el pedido lo garantiza la transacción de SaveChanges; InMemory no tiene transacciones
        }

        [TestMethod]
        public async Task Cancel_Twice_ReturnsStockOnce()
        {
            Assert.IsTrue(await ChangeStatusAsync(OrderStatus.Cancelled, TestData.Owner));
            Assert.IsFalse(await ChangeStatusAsync(OrderStatus.Cancelled, TestData.Owner));

            using var check = NewContext();
            Assert.AreEqual(13F, check.Products.Single().Stock);
        }

        [TestMethod]
        [DataRow(OrderStatus.Sent)]
        [DataRow(OrderStatus.Confirmed)]
        [DataRow(OrderStatus.New)]
        public async Task NewOrder_CannotSkipSteps(OrderStatus status)
        {
            Assert.IsFalse(await ChangeStatusAsync(status));
        }

        [TestMethod]
        public async Task Order_FollowsDispatchSendConfirm_AndThenCannotBeCancelled()
        {
            Assert.IsTrue(await ChangeStatusAsync(OrderStatus.Dispatched));
            Assert.IsTrue(await ChangeStatusAsync(OrderStatus.Sent));
            Assert.IsTrue(await ChangeStatusAsync(OrderStatus.Confirmed));
            Assert.IsFalse(await ChangeStatusAsync(OrderStatus.Cancelled));
        }

        [TestMethod]
        public void OrderDetail_ValueUsesStoredPrice()
        {
            var detail = new OrderDetail { Quantity = 3, Price = 100M, Product = new Product { Price = 500M } };

            Assert.AreEqual(300M, detail.Value);
        }

        [TestMethod]
        [DataRow(0F)]
        [DataRow(-5F)]
        public void CartQuantity_MustBePositive(float quantity)
        {
            Assert.IsFalse(IsValid(new TemporalOrderDTO { ProductId = 1, Quantity = quantity }));
        }

        [TestMethod]
        [DataRow(-1, 1F)]
        [DataRow(1, -1F)]
        public void Product_RejectsNegativePriceOrStock(int price, float stock)
        {
            Assert.IsFalse(IsValid(new ProductDTO { Name = "a", Description = "a", Price = price, Stock = stock }));
        }

        private static bool IsValid(object model) =>
            Validator.TryValidateObject(model, new ValidationContext(model), null, true);
    }
}
