using Microsoft.EntityFrameworkCore;
using Orders.Backend.Data;
using Orders.Shared.Entities;
using Orders.Shared.Enums;
using Orders.Shared.Responses;

namespace Orders.Backend.Helpers
{
    public class OrdersHelper : IOrdersHelper
    {
        private readonly DataContext _context;

        public OrdersHelper(DataContext context)
        {
            _context = context;
        }

        public async Task<ActionResponse<bool>> ProcessOrderAsync(string email, string remarks)
        {
            var user = await _context.Users.FirstOrDefaultAsync(x => x.Email == email);
            if (user == null)
            {
                return Fail("Usuario no válido");
            }

            var temporalOrders = await _context.TemporalOrders
                .Include(x => x.Product)
                .Where(x => x.UserId == user.Id)
                .ToListAsync();
            if (temporalOrders.Count == 0)
            {
                return Fail("No hay detalle en la orden");
            }

            if (temporalOrders.Any(x => x.Quantity <= 0))
            {
                return Fail("Las cantidades deben ser mayores que cero.");
            }

            // Se suma por producto: el carrito puede tener varias líneas del mismo
            var requested = temporalOrders.GroupBy(x => x.Product!);
            foreach (var group in requested)
            {
                var product = group.Key;
                var quantity = group.Sum(x => x.Quantity);
                if (product.Stock < quantity)
                {
                    return Fail($"Lo sentimos no tenemos existencias suficientes del producto {product.Name}, para tomar su pedido. Por favor disminuir la cantidad o sustituirlo por otro.");
                }

                product.Stock -= quantity;
            }

            _context.Orders.Add(new Order
            {
                Date = DateTime.UtcNow,
                User = user,
                Remarks = remarks,
                OrderStatus = OrderStatus.New,
                OrderDetails = temporalOrders.Select(x => new OrderDetail
                {
                    Product = x.Product,
                    Price = x.Product!.Price,
                    Quantity = x.Quantity,
                    Remarks = x.Remarks,
                }).ToList()
            });
            _context.TemporalOrders.RemoveRange(temporalOrders);

            try
            {
                // Un único guardado: pedido, inventario y carrito se aplican juntos o no se aplica nada
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                return Fail("El inventario cambió mientras se procesaba el pedido. Por favor intenta de nuevo.");
            }

            return new ActionResponse<bool> { WasSuccess = true };
        }

        private static ActionResponse<bool> Fail(string message) => new() { WasSuccess = false, Message = message };
    }
}
