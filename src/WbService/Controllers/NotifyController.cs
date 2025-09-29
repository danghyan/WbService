using Fwb.Core.Entities;
using FwbService.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using Microsoft.AspNetCore.Authorization;
using WbService.Infrastructure.Data;
using WbService.Notification.Interfaces;

[ApiController]
[Route("Notify")]
public class NotifyController : Controller
{
    private readonly AppDbContext _db;
    private readonly ITelegramService _telegramService;

    private static IEnumerable<long> tgRecivers = new long[] { 88596248, 1397387765 };


    public NotifyController(AppDbContext db, IEmailService emailService, ITelegramService telegramService)
    {
        _db = db;
        _telegramService = telegramService;
    }

    [HttpPost("Notify")]
    public async Task<IActionResult> Notify([FromBody] NotifyRequest request)
    {
        try
        {
            await _telegramService.SendMessageAsync(tgRecivers, request.Title);
        }
        catch (Exception ex)
        {
            return Ok();
        }

        return Ok();
    }

    public class NotifyRequest
    {
        public string Title { get; set; }
        public string Message { get; set; }
    }
}
