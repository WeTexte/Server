using System.Collections.Concurrent;
using System.Text.Json;
using System.Threading.Channels;
using WeText.Database;
using WeText.utils;
using DbChannel = WeText.Database.Models.Channel;

namespace WeText.Api;

public sealed class EventBroadcaster(WeTextDb db)
{
    private static readonly ContextLogger Log = Logger.For<EventBroadcaster>();

    
}