using Orders.Backend.Data;
using Orders.Backend.Repositories.Implementations;
using Orders.Shared.DTOs;
using Orders.Shared.Enums;
using Orders.Tests.Helpers;

namespace Orders.Tests.Security
{
    [TestClass]
    public class OwnershipTests
    {
        private DataContext _context = null!;
        private OrdersRepository _orders = null!;
        private TemporalOrdersRepository _cart = null!;

        [TestInitialize]
        public void Setup()
        {
            _context = new DataContext(TestData.Seed());
            var users = TestData.Users(_context).Object;
            _orders = new OrdersRepository(_context, users);
            _cart = new TemporalOrdersRepository(_context, users);
        }

        [TestMethod]
        [DataRow(TestData.Owner, true)]
        [DataRow(TestData.Admin, true)]
        [DataRow(TestData.Stranger, false)]
        public async Task GetOrder_OnlyOwnerOrAdmin(string email, bool expected)
        {
            var response = await _orders.GetAsync(email, 1);

            Assert.AreEqual(expected, response.WasSuccess);
        }

        [TestMethod]
        public async Task CancelOrder_Stranger_DoesNotChangeOrderNorStock()
        {
            var response = await _orders.UpdateFullAsync(TestData.Stranger, new OrderDTO { Id = 1, OrderStatus = OrderStatus.Cancelled });

            Assert.IsFalse(response.WasSuccess);
            Assert.AreEqual(OrderStatus.New, _context.Orders.Single().OrderStatus);
            Assert.AreEqual(10F, _context.Products.Single().Stock);
        }

        [TestMethod]
        public async Task GetCartLine_Stranger_Fails()
        {
            Assert.IsFalse((await _cart.GetAsync(TestData.Stranger, 1)).WasSuccess);
            Assert.IsTrue((await _cart.GetAsync(TestData.Owner, 1)).WasSuccess);
        }

        [TestMethod]
        public async Task UpdateCartLine_Stranger_DoesNotChange()
        {
            var response = await _cart.PutFullAsync(TestData.Stranger, new TemporalOrderDTO { Id = 1, Quantity = 9 });

            Assert.IsFalse(response.WasSuccess);
            Assert.AreEqual(2F, _context.TemporalOrders.Single().Quantity);
        }

        [TestMethod]
        public async Task DeleteCartLine_OnlyOwner()
        {
            Assert.IsFalse((await _cart.DeleteAsync(TestData.Stranger, 1)).WasSuccess);
            Assert.AreEqual(1, _context.TemporalOrders.Count());

            Assert.IsTrue((await _cart.DeleteAsync(TestData.Owner, 1)).WasSuccess);
            Assert.AreEqual(0, _context.TemporalOrders.Count());
        }
    }
}
