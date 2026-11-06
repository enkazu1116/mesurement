using MeasurementSystemAPI.Helper;
using MeasurementSystemAPI.Models;
using MeasurementSystemAPI.Models.Database;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Internal;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Security.Claims;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory;

namespace MeasurementSystemAPI.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class WindowPhotoController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<WindowPhotoController> _logger;
        private readonly IConfiguration _configuration;

        // Path.Combineメソッドは"/"や":"、"\"で終わるときは結合の際に"\"が付加されないで結合される
        private readonly string photoDirectory;
        private readonly string photoUrl;

        const int OrgImageSize = 1000;
        const int SmallImageSize = 160;

        private string OperatorName =>
            User?.Identity?.Name
            ?? User?.FindFirst("username")?.Value
            ?? User?.FindFirst(ClaimTypes.Name)?.Value
            ?? "system";

        public WindowPhotoController(ApplicationDbContext context, ILogger<WindowPhotoController> logger, IConfiguration configuration)
        {
            _context = context;
            _logger = logger;
            _configuration = configuration;
            photoDirectory = _configuration["ImageSettings:Directory"] ?? "D:\\MeasurementSystemImages";
            photoUrl = _configuration["ImageSettings:URL"]!;
        }

        // GET: api/WindowPhotoController
        [HttpGet("get-windowphotos")]
        public async Task<ActionResult<IEnumerable<WindowPhotoViewModel>>> GetWindowPhotos(int windowNumberId)
        {
            try
            {
                string lrPhotoDirectory;

                // 保存先フォルダ(WindowNumberIdごと)
                lrPhotoDirectory = Path.Combine(photoUrl, "WindowPhotos", windowNumberId.ToString());

                var photos = await _context.TWindowPhotos
                            .Where(p => p.WindowNumberId == windowNumberId && p.DeleteFlag == false)
                            .Select(x => new WindowPhotoViewModel
                            {
                                Id = x.Id,
                                WindowNumberId = x.WindowNumberId,
                                Image = null,
                                PhotoUrl = Path.Combine(lrPhotoDirectory, $"{x.FileName}_small.jpg").Replace("\\", "/"),
                                InsertUser = x.InsertUser,
                                InsertDateTime = x.InsertDateTime.ToString("yyyy/MM/dd HH:mm:ss"),
                                UpdateUser = x.UpdateUser,
                                UpdateDateTime = x.UpdateDateTime.ToString("yyyy/MM/dd HH:mm:ss"),
                            }).ToListAsync();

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

                string nowTime = DateTime.Now.ToString("yyyyMMddHHmmss");

                // 写真のファイル名：アップロード日付_ユーザー名.png
                string FileName = $"{nowTime}_{model.InsertUser}";

                string lrPhotoDirectory;

                // 保存先フォルダ(WindowNumberIdごと)
                lrPhotoDirectory = Path.Combine(photoDirectory, "WindowPhotos", model.WindowNumberId.ToString());

                // 写真をサーバーに保存する
                // 保存先フォルダがない場合は作成する
                if (!Directory.Exists(lrPhotoDirectory))
                {
                    Directory.CreateDirectory(lrPhotoDirectory);
                }

                // ファイルパスを設定する
                var filePath = Path.Combine(lrPhotoDirectory, FileName.ToString()) + ".jpg";
                var smallfilePath = Path.Combine(lrPhotoDirectory, FileName.ToString()) + "_small.jpg";

                // 画像をbyteに変換する
                //byte[] photoBytes = Convert.FromBase64String(photoInfoReq.Image);
                // Base32から画像を生成
                Bitmap? Sourceimage = GenerateImageFromBase64(model.Image);

                Bitmap? SmallImage = null;
                // 生成した画像を複製・リサイズ&トリミング
                if (Sourceimage != null)
                {
                    Bitmap resizeBitmap = ImageTriming(Sourceimage, OrgImageSize);
                    resizeBitmap.Save(filePath);

                    SmallImage = ImageTriming(Sourceimage, SmallImageSize);
                    // 画像ファイルを保存
                    if (SmallImage != null)
                    {   // 画像ファイルを保存
                        SmallImage.Save(smallfilePath);
                    }
                }

                TWindowPhoto newPhoto = new TWindowPhoto
                {
                    WindowNumberId = model.WindowNumberId,
                    FileName = FileName,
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


        /// <summary>
        /// 文字列(Base32型式)から画像を生成する
        /// </summary>
        /// <param name="Base32">Base32型の文字列</param>
        /// <returns></returns>
        private Bitmap? GenerateImageFromBase64(string Base32)
        {
            if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                return null;
            }

            byte[] imageBytes = Convert.FromBase64String(Base32);
            MemoryStream ms = new MemoryStream(imageBytes);
            Bitmap image = new Bitmap(ms);

            return image;
        }

        /// <summary>
        /// 引数の画像を定数SmallImageSize x SmallImageSizeのサイズにリサイズ&トリミングする
        /// </summary>
        /// <param name="image">加工する画像</param>
        private Bitmap? ImageTriming(Bitmap image, int resize)
        {
            if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                return null;
            }
            int imageWidth = image.Width;
            int imageHeight = image.Height;

            float resizeRate;
            if (imageWidth > imageHeight)
            {
                resizeRate = resize / (float)imageHeight;
            }
            else
            {
                resizeRate = resize / (float)imageWidth;
            }

            // リサイズ
            Bitmap ResizeImage = new Bitmap(image, (int)(imageWidth * resizeRate), (int)(imageHeight * resizeRate));

            //imageWidth = ResizeImage.Width;
            //imageHeight = ResizeImage.Height;

            //int imageCenterVer = imageWidth / 2;
            //int imageCenterHor = imageHeight / 2;

            //Rectangle rect = new Rectangle(imageCenterVer - (SmallImageSize / 2), imageCenterHor - (SmallImageSize / 2), SmallImageSize, SmallImageSize);
            //Bitmap SmallImage = ResizeImage.Clone(rect, ResizeImage.PixelFormat);

            return ResizeImage;
        }

    }
}
