using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Moq;
using QuizVerse.Controllers;
using QuizVerse.Models;
using QuizVerse.Repositories;
using QuizVerse.Services;
using QuizVerse.ViewModels;
using System.Security.Claims;
using Xunit;

namespace QuizVerse.Tests;

public class ContactControllerTests
{
    private readonly Mock<IRepository<ContactMessage>> _repo = new();
    private readonly Mock<INotificationService> _notify = new();
    private readonly Mock<IContactEmailService> _email = new();

    private ContactController CreateController()
    {
        // the fake repository returns whatever it is asked to save
        _repo.Setup(r => r.AddAsync(It.IsAny<ContactMessage>()))
             .ReturnsAsync((ContactMessage m) => m);

        var controller = new ContactController(_repo.Object, _notify.Object, _email.Object);
        controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() };
        controller.TempData = new TempDataDictionary(controller.HttpContext, Mock.Of<ITempDataProvider>());
        return controller;
    }

    private static ContactViewModel ValidForm() => new()
    {
        Name = "Ayesha",
        Email = "ayesha@example.com",
        Subject = "Feedback",
        Message = "Great quizzes!"
    };

    [Fact]
    public void Get_ReturnsAnEmptyForm_ForAnAnonymousVisitor()
    {
        var controller = CreateController();

        var result = controller.Index();

        var view = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<ContactViewModel>(view.Model);
        Assert.Equal(string.Empty, model.Name);
    }

    [Fact]
    public async Task Post_ValidForm_SavesTheMessage_NotifiesAdmins_AndRedirects()
    {
        var controller = CreateController();

        var result = await controller.Index(ValidForm());

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("Index", redirect.ActionName);
        Assert.NotNull(controller.TempData["Success"]);

        _repo.Verify(r => r.AddAsync(It.Is<ContactMessage>(m =>
            m.Name == "Ayesha" &&
            m.Email == "ayesha@example.com" &&
            m.Subject == "Feedback" &&
            m.Body == "Great quizzes!")), Times.Once);

        _notify.Verify(n => n.NotifyRoleAsync("Admin", It.IsAny<string>(), It.IsAny<string?>()), Times.Once);
        _email.Verify(e => e.SendToAdminAsync(It.IsAny<ContactMessage>()), Times.Once);
    }

    [Fact]
    public async Task Post_InvalidModel_ReturnsTheForm_AndSavesNothing()
    {
        var controller = CreateController();
        controller.ModelState.AddModelError("Email", "Email is required.");
        var form = ValidForm();

        var result = await controller.Index(form);

        var view = Assert.IsType<ViewResult>(result);
        Assert.Same(form, view.Model);
        _repo.Verify(r => r.AddAsync(It.IsAny<ContactMessage>()), Times.Never);
        _notify.Verify(n => n.NotifyRoleAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string?>()), Times.Never);
    }

    [Fact]
    public async Task Post_WhenTheHiddenHoneypotIsFilled_SavesNothing()
    {
        var controller = CreateController();
        var form = ValidForm();
        form.Website = "http://spam.example";

        var result = await controller.Index(form);

        Assert.IsType<RedirectToActionResult>(result);
        _repo.Verify(r => r.AddAsync(It.IsAny<ContactMessage>()), Times.Never);
    }
    [Fact]
    public void Get_RedirectsAdmins_ToTheInbox()
    {
        var controller = CreateController();
        controller.ControllerContext.HttpContext.User = new ClaimsPrincipal(
            new ClaimsIdentity(new[] { new Claim(ClaimTypes.Role, "Admin") }, "test"));

        var result = controller.Index();

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("Messages", redirect.ControllerName);
    }
}