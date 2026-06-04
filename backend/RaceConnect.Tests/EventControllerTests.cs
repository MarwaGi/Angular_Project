using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.AspNetCore.Mvc;
using Moq;
using RaceConnect.Controllers;
using RaceConnect.Repositories;
using Microsoft.AspNetCore.Hosting;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace RaceConnect.Tests
{
    [TestClass]
    public class EventControllerTests
    {
        private Mock<IEventRepository> _repoMock;
        private Mock<IWebHostEnvironment> _envMock;
        private EventController _controller;

        [TestInitialize]
        public void Setup()
        {
            _repoMock = new Mock<IEventRepository>();
            _envMock = new Mock<IWebHostEnvironment>();
            _envMock.Setup(e => e.WebRootPath).Returns("wwwroot");

            _controller = new EventController(
                _repoMock.Object,
                _envMock.Object
            );
        }

        [TestMethod]
        public async Task GetEvents_ReturnsOkResult()
        {
            // Arrange
            _repoMock
                .Setup(r => r.GetAllEvents())
                .ReturnsAsync(new List<metiers.Event>());

            // Act
            var result = await _controller.GetEvents();

            // Assert
            Assert.IsNotNull(result);
            Assert.IsInstanceOfType(result, typeof(OkObjectResult));
        }
    }
}
