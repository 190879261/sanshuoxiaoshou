﻿﻿﻿﻿﻿﻿﻿using Furion.EventBus;
using Microsoft.Extensions.Hosting;

namespace MyFurionApi.Application;

/// <summary>
/// 后台持续运行的任务
/// </summary>
public class ReceiveWorker : BackgroundService
{
    private readonly ILogger<ReceiveWorker> _logger;
    private readonly IEventPublisher _publisher;

    private readonly int _delay;

    public ReceiveWorker(ILogger<ReceiveWorker> logger, IConfiguration config, IEventPublisher publisher)
    {
        _logger = logger;
        _publisher = publisher;
        _delay = config.Get<int>("AppSettings:Interval");
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (_delay < 1) return;
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await _publisher.PublishAsync("Pub:Event1", cancellationToken: stoppingToken);
            }
            catch (OperationCanceledException)
            {
                _logger.LogInformation("操作被取消.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "发生错误.");
            }
            await Task.Delay(TimeSpan.FromMinutes(_delay), stoppingToken);
        }
    }

    public override void Dispose()
    {
        base.Dispose();
    }
}