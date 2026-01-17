using DoAnCoSo.Models; // Namespace chứa AppDbContext
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DoAnCoSo.Services
{
    public class LowStockBackgroundService : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<LowStockBackgroundService> _logger;
        // Thời gian quét: Ví dụ 1 tiếng 1 lần. Để test bạn có thể chỉnh thành 1 phút (TimeSpan.FromMinutes(1))
        private readonly TimeSpan _period = TimeSpan.FromHours(1);

        public LowStockBackgroundService(IServiceProvider serviceProvider, ILogger<LowStockBackgroundService> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                _logger.LogInformation("Đang quét kho tìm sản phẩm sắp hết hàng...");

                try
                {
                    using (var scope = _serviceProvider.CreateScope())
                    {
                        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                        var emailService = scope.ServiceProvider.GetRequiredService<IEmailService>();

                        // Lấy các sản phẩm có tồn kho dưới 10
                        var lowStockProducts = await context.Products
                            .Where(p => p.StockQty <= 10)
                            .ToListAsync(stoppingToken);

                        if (lowStockProducts.Any())
                        {
                            var subject = $"[CẢNH BÁO] Có {lowStockProducts.Count} sản phẩm sắp hết hàng";
                            var body = "<h3>Danh sách sản phẩm cần nhập thêm:</h3><ul>";

                            foreach (var p in lowStockProducts)
                            {
                                body += $"<li><b>{p.Name}</b> (ID: {p.ProductID}) - Còn lại: <span style='color:red'>{p.StockQty}</span></li>";
                            }
                            body += "</ul><p>Vui lòng kiểm tra hệ thống.</p>";

                            await emailService.SendEmailAsync(subject, body);
                            _logger.LogInformation("Đã gửi email cảnh báo.");
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Lỗi khi chạy Background Service");
                }

                // Chờ đến lần quét tiếp theo
                await Task.Delay(_period, stoppingToken);
            }
        }
    }
}