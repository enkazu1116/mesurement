using MeasurementSystemAPI;
using MeasurementSystemAPI.Helper;
using MeasurementSystemAPI.Models.Database;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

namespace MeasurementSystemAPI.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class MCustomersController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<MCustomersController> _logger;

        private string OperatorName =>
            User?.Identity?.Name
            ?? User?.FindFirst("username")?.Value
            ?? User?.FindFirst(ClaimTypes.Name)?.Value
            ?? "system";

        public MCustomersController(ApplicationDbContext context, ILogger<MCustomersController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // GET: api/MCustomers/
        [HttpGet]
        public async Task<ActionResult<IEnumerable<MCustomer>>> GetMCustomers()
        {
            try
            {
                Log.LogCallRequest(this, _logger);

                // ユーザID取得 (ClaimsPrincipalから取得)
                if (!User.TryGetUserId(out var userId))
                {
                    return BadRequest("invalid user id");
                }

                List<CustomerViewModel>? customers = null;

                if (User.IsInRole("admin"))
                {   // 管理者の場合、全ての顧客情報を返す
                    customers = await _context.MCustomers
                    .Where(c => c.DeleteFlag == false)
                    .OrderBy(c => c.Code)
                    .Select(x => new CustomerViewModel
                    {
                        Id = x.Id,
                        Code = x.Code ?? "-",
                        Name = x.Name,
                        UpdateDateTime = x.UpdateDateTime.ToString("yyyy/MM/dd HH:mm:ss")
                    }).ToListAsync();

                }
                else
                {   // 作業者の場合、割当てされた現場の顧客情報のみを返す
                    var assign = await _context.MAssignments
                        .Where(a => a.UserId == userId! && a.DeleteFlag == false)
                        .Select(a => a.SiteId)
                        .ToListAsync();

                    if (assign == null || assign.Count == 0)
                    {
                        return NotFound("割当てられた顧客情報がありません。");
                    }

                    var assignCustomerIds = await _context.MSites
                        .Where(s => assign.Contains(s.Id))
                        .Select(s => s.CustomerId)
                        .ToListAsync();

                    customers = await _context.MCustomers
                        .Where(c => assignCustomerIds.Contains(c.Id) && c.DeleteFlag == false)
                        .OrderBy(c => c.Code)
                        .Select(x => new CustomerViewModel
                        {
                            Id = x.Id,
                            Code = x.Code,
                            Name = x.Name,
                            UpdateDateTime = x.UpdateDateTime.ToString("yyyy/MM/dd HH:mm:ss")
                        }).ToListAsync();
                }

                return Ok(customers);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex.Message);
                return BadRequest(ex.Message);
            }
        }

        // POST: api/MCustomers/
        [HttpPost("add-customer")]
        public async Task<ActionResult<bool>> AddCustomer(string? customerCode, string? customerName)
        {
            try
            {
                Log.LogCallRequest(this, _logger);

                if (string.IsNullOrEmpty(customerName))
                {
                    _logger.LogError("customerName is Null or Empty");
                    return BadRequest("顧客名が指定されていません。");
                }

                // 追加する棟情報を作成
                MCustomer? addCustomer = new MCustomer
                {
                    Name = customerName,
                    Code = customerCode,
                    DeleteFlag = false,
                    InsertUser = OperatorName,
                    InsertDateTime = DateTime.Now,
                    UpdateUser = OperatorName,
                    UpdateDateTime = DateTime.Now
                };

                _context.Add(addCustomer);
                await _context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex.Message);
                return BadRequest(ex.Message);
            }

            return Ok("success");
        }

        // PUT: api/MCustomers/
        [HttpPut("edit-customer")]
        public async Task<ActionResult<bool>> EditCustomer(CustomerViewModel model)
        {
            MCustomer? target;
            try
            {
                Log.LogCallRequest(this, _logger);

                target = await _context.MCustomers
                    .Where(s => s.Id == model.Id && s.DeleteFlag == false)
                    .FirstOrDefaultAsync();

                if (target == null)
                {
                    return NotFound();
                }

                DateTime dateTime = DateTime.Now;
                target.Name = model.Name;
                target.Code = model.Code;
                target.UpdateUser = OperatorName;
                target.UpdateDateTime = dateTime;

                await _context.SaveChangesAsync();

                return Ok("success");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex.Message);
                return BadRequest(ex.Message);
            }
        }


        // PUT: api/MCustomers/
        [HttpPut("delete-customer")]
        public async Task<ActionResult<bool>> DeleteCustomer(int id)
        {
            MCustomer? target;
            try
            {
                Log.LogCallRequest(this, _logger);

                target = await _context.MCustomers
                    .Where(s => s.Id == id && s.DeleteFlag == false)
                    .FirstOrDefaultAsync();

                if (target == null)
                {
                    return NotFound($"該当するデータがありません。");
                }

                DateTime dateTime = DateTime.Now;
                target.DeleteFlag = true;
                target.UpdateUser = OperatorName;
                target.UpdateDateTime = dateTime;

                await _context.SaveChangesAsync();

                return Ok("success");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex.Message);
                return BadRequest(ex.Message);
            }
        }

    }
}
