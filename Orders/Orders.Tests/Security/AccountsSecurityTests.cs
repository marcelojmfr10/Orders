using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Moq;
using Orders.Backend.Controllers;
using Orders.Backend.Helpers;
using Orders.Backend.UnitsOfWork.Interfaces;
using Orders.Shared.DTOs;
using Orders.Shared.Entities;
using Orders.Shared.Enums;
using Orders.Tests.Helpers;
using System.Reflection;
using System.Text.Json;

namespace Orders.Tests.Security
{
    [TestClass]
    public class AccountsSecurityTests
    {
        private Mock<IUsersUnitOfWork> _users = null!;
        private AccountsController _controller = null!;
        private User? _created;

        [TestInitialize]
        public void Setup()
        {
            _users = new Mock<IUsersUnitOfWork>();
            _users.Setup(x => x.AddUserAsync(It.IsAny<User>(), It.IsAny<string>()))
                .Callback<User, string>((user, _) => _created = user)
                .ReturnsAsync(IdentityResult.Failed(new IdentityError()));
            _controller = new AccountsController(_users.Object, Mock.Of<IConfiguration>(), Mock.Of<IFileStorage>(), Mock.Of<IMailHelper>());
        }

        private static UserDTO NewUser(UserType type) => new()
        {
            Email = "new@test.com",
            Password = "123456",
            UserType = type,
            EmailConfirmed = true,
            Id = "chosen-by-client"
        };

        [TestMethod]
        public async Task CreateUser_AnonymousAskingForAdmin_IsForbidden()
        {
            var result = await _controller.As().CreateUser(NewUser(UserType.Admin));

            Assert.IsInstanceOfType<ForbidResult>(result);
            Assert.IsNull(_created);
        }

        [TestMethod]
        public async Task CreateUser_AdminCanCreateAdmin()
        {
            await _controller.As(TestData.Admin, "Admin").CreateUser(NewUser(UserType.Admin));

            Assert.AreEqual(UserType.Admin, _created!.UserType);
        }

        [TestMethod]
        public async Task CreateUser_IgnoresServerControlledFields()
        {
            await _controller.As().CreateUser(NewUser(UserType.User));

            Assert.IsFalse(_created!.EmailConfirmed);
            Assert.AreNotEqual("chosen-by-client", _created.Id);
            Assert.AreEqual("new@test.com", _created.UserName);
        }

        [TestMethod]
        public async Task RecoverPassword_UnknownEmail_DoesNotRevealIt()
        {
            var result = await _controller.As().RecoverPasswordAsync(new EmailDTO { Email = "nobody@test.com" });

            Assert.IsInstanceOfType<NoContentResult>(result);
        }

        [TestMethod]
        public async Task ResendToken_UnknownEmail_DoesNotRevealIt()
        {
            var result = await _controller.As().ResendTokenAsync(new EmailDTO { Email = "nobody@test.com" });

            Assert.IsInstanceOfType<NoContentResult>(result);
        }

        [TestMethod]
        public void SerializedUser_HasNoCredentials()
        {
            var json = JsonSerializer.Serialize(new User { PasswordHash = "hash", SecurityStamp = "stamp", ConcurrencyStamp = "conc" });

            Assert.IsFalse(json.Contains("hash"));
            Assert.IsFalse(json.Contains("stamp"));
            Assert.IsFalse(json.Contains("conc\""));
        }

        [TestMethod]
        [DataRow(typeof(ProductsController))]
        [DataRow(typeof(CategoriesController))]
        [DataRow(typeof(CountriesController))]
        [DataRow(typeof(StatesController))]
        [DataRow(typeof(CitiesController))]
        public void CatalogControllers_RequireAdmin(Type controller)
        {
            Assert.AreEqual("Admin", controller.GetCustomAttribute<AuthorizeAttribute>()!.Roles);
        }

        [TestMethod]
        [DataRow("GetAsync")]
        [DataRow("GetPagesAsync")]
        public void UserListing_RequiresAdmin(string action)
        {
            var method = typeof(AccountsController).GetMethod(action, new[] { typeof(PaginationDTO) })!;

            Assert.AreEqual("Admin", method.GetCustomAttribute<AuthorizeAttribute>()?.Roles);
        }

        [TestMethod]
        public void Pagination_RejectsNonPositiveValues()
        {
            var pagination = new PaginationDTO { Page = -1, RecordsNumber = 0 };

            Assert.AreEqual(1, pagination.Page);
            Assert.AreEqual(10, pagination.RecordsNumber);
        }
    }
}
