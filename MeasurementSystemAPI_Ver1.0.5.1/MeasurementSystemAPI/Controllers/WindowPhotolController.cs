using MeasurementSystemAPI.Helper;
using MeasurementSystemAPI.Models;
using MeasurementSystemAPI.Models.Database;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Internal;
using MeasurementSystemAPI.Services;
using System.Collections.Generic;
using System.Security.Claims;
using SkiaSharp;

namespace MeasurementSystemAPI.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class WindowPhotoController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<WindowPhotoController> _logger;
        private readonly ICloudObjectStorage _storage;

        // Path.Combineメソッドは"/"や":"、"\"で終わるときは結合の際に"\"が付加されないで結合される

        private string OperatorName =>
            User?.Identity?.Name
            ?? User?.FindFirst("username")?.Value
            ?? User?.FindFirst(ClaimTypes.Name)?.Value
            ?? "system";

        public WindowPhotoController(ApplicationDbContext context, ILogger<WindowPhotoController> logger, ICloudObjectStorage storage)
        {
            _context = context;
            _logger = logger;
            _storage = storage;
        }

        // GET: api/WindowPhotoController
        [HttpGet("get-windowphotos")]
        public async Task<ActionResult<IEnumerable<WindowPhotoViewModel>>> GetWindowPhotos(int windowNumberId)
        {
            try
            {
                var rows = await _context.TWindowPhotos
                            .Where(p => p.WindowNumberId == windowNumberId && p.DeleteFlag == false)
                            .ToListAsync();

                var photos = new List<WindowPhotoViewModel>();
                foreach (var row in rows)
                {
                    photos.Add(new WindowPhotoViewModel
                    {
                        Id = row.Id,
                        WindowNumberId = row.WindowNumberId,
                        Image = null,
                        PhotoUrl = await _storage.CreateReadUrlAsync(_storage.ImageBucket, $"WindowPhotos/{windowNumberId}/{row.FileName}_small.jpg"),
                        InsertUser = row.InsertUser,
                        InsertDateTime = row.InsertDateTime.ToString("yyyy/MM/dd HH:mm:ss"),
                        UpdateUser = row.UpdateUser,
                        UpdateDateTime = row.UpdateDateTime.ToString("yyyy/MM/dd HH:mm:ss"),
                    });
                }

                if (photos != null)
                {
                    return Ok(photos);
                }
                else
                {
                    return NotFound("写真データがありません。");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex.ToString());
                return BadRequest(ex.Message);
            }
        }

        // POST: api/WindowPhotoController
        [HttpPost("add-windowphoto")]
        public async Task<IActionResult> AddWindowPhoto(WindowPhotoViewModel? model)
        {
            Log.LogCallRequest(this, _logger);

            try
            {
                if (model == null)
                {
                    return BadRequest();
                }

                // 写真データがあるか確認
                if (string.IsNullOrEmpty(model.Image))
                {
                    return BadRequest("写真データが空です。");
                }

                // ユーザ名がnullの時guestに設定する
                model.InsertUser ??= "guest";

                var timestamp = DateTime.UtcNow.ToString("yyyyMMddHHmmssfff");
                var safeUser = string.Concat(model.InsertUser.Where(char.IsLetterOrDigit).Take(32));
                var fileName = $"{timestamp}_{safeUser}_{Guid.NewGuid():N}";
                var base64 = model.Image.Contains(',') ? model.Image[(model.Image.IndexOf(',') + 1)..] : model.Image;
                var sourceBytes = Convert.FromBase64String(base64);
                using var sourceImage = SKBitmap.Decode(sourceBytes);
                if (sourceImage is null)
                {
                    return BadRequest("画像データを読み込めません。");
                }

                var originalBytes = EncodeResizedJpeg(sourceImage, 1000, 85);
                var smallBytes = EncodeResizedJpeg(sourceImage, 160, 80);

                await using (var original = new MemoryStream(originalBytes, writable: false))
                    await _storage.UploadAsync(_storage.ImageBucket, $"WindowPhotos/{model.WindowNumberId}/{fileName}.jpg", original, "image/jpeg", HttpContext.RequestAborted);
                await using (var small = new MemoryStream(smallBytes, writable: false))
                    await _storage.UploadAsync(_storage.ImageBucket, $"WindowPhotos/{model.WindowNumberId}/{fileName}_small.jpg", small, "image/jpeg", HttpContext.RequestAborted);

                TWindowPhoto newPhoto = new TWindowPhoto
                {
                    WindowNumberId = model.WindowNumberId,
                    FileName = fileName,
                    DeleteFlag = false,
                    InsertUser = OperatorName,
                    InsertDateTime = DateTime.Now,
                    UpdateUser = OperatorName,
                    UpdateDateTime = DateTime.Now,
                };

                // データベースに追加
                _context.TWindowPhotos.Add(newPhoto);

                // データベースに保存
                await _context.SaveChangesAsync();

                return Ok();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex.ToString());
                return BadRequest(ex.Message);
            }
        }

        private static byte[] EncodeResizedJpeg(SKBitmap source, int maxEdge, int quality)
        {
            var scale = Math.Min(1f, maxEdge / (float)Math.Max(source.Width, source.Height));
            var width = Math.Max(1, (int)Math.Round(source.Width * scale));
            var height = Math.Max(1, (int)Math.Round(source.Height * scale));
            using var resized = new SKBitmap(new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Premul));
            using (var canvas = new SKCanvas(resized))
            {
                canvas.Clear(SKColors.White);
                canvas.DrawBitmap(source, new SKRect(0, 0, width, height));
                canvas.Flush();
            }
            using var image = SKImage.FromBitmap(resized);
            using var encoded = image.Encode(SKEncodedImageFormat.Jpeg, quality);
            return encoded.ToArray();
        }


        // POST: api/WindowPhotoController
        [HttpPost("delete-windowphotos")]
        public async Task<ActionResult<bool>> DeleteWindowPhotos(List<WindowPhotoViewModel> listPhoto)
        {
            try
            {
                if (listPhoto != null && listPhoto.Count <= 0)
                {
                    return BadRequest();
                }

                foreach (var photo in listPhoto)
                {
                    var targetPhoto = await _context.TWindowPhotos
                                .Where(p => p.Id == photo.Id && p.DeleteFlag == false)
                                .FirstOrDefaultAsync();
                    if (targetPhoto != null)
                    {
                        targetPhoto.DeleteFlag = true;
                        targetPhoto.UpdateUser = OperatorName;
                        targetPhoto.UpdateDateTime = DateTime.Now;
                    }
                }

                await _context.SaveChangesAsync();

                return Ok(true);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex.ToString());
                return BadRequest(ex.Message);
            }
        }


    }
}
