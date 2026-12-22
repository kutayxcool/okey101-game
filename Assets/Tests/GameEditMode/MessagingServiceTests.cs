using System.Collections.Generic;
using System.Threading.Tasks;
using NUnit.Framework;
using Okey.Game;

namespace Okey.Tests
{
    public class MessagingServiceTests
    {
        sealed class MockTransport : IFriendMessageTransport
        {
            public bool IsReady { get; set; } = true;
            public string NotReadyReason => "Bağlantı yok";
            public readonly List<(string targetId, FriendChatPayload payload)> Sent = new();

            public Task SendAsync(string targetUserId, FriendChatPayload payload)
            {
                Sent.Add((targetUserId, payload));
                return Task.CompletedTask;
            }
        }

        [Test]
        public void SendAndReceiveTracksHistoryUnreadAndActiveChat()
        {
            var transport = new MockTransport();
            var svc = new MessagingService(transport, persist: false);

            FriendMessage arrived = null;
            svc.MessageArrived += m => arrived = m;

            string err = svc.SendTextAsync("f1", "Ahmet", "Ben", "  <b>Selam!</b>  ").GetAwaiter().GetResult();
            Assert.IsNull(err);
            Assert.AreEqual(1, transport.Sent.Count);
            Assert.AreEqual("bSelam!/b", transport.Sent[0].payload.text);
            Assert.AreEqual(0, svc.UnreadCount("f1"));

            // Sohbet açık değilken gelen mesaj okunmamış sayısını artırır.
            svc.ReceiveIncoming("f1", "Ahmet", new FriendChatPayload { text = "Aleyküm selam", senderName = "Ahmet" });
            Assert.NotNull(arrived);
            Assert.AreEqual(1, svc.UnreadCount("f1"));
            Assert.AreEqual(1, svc.TotalUnreadCount);
            Assert.AreEqual(2, svc.GetMessages("f1").Count);

            // Sohbeti açınca okunmamış sıfırlanır ve açıkken gelen mesaj okunmamış eklemez.
            svc.SetActivePeer("f1");
            Assert.AreEqual(0, svc.UnreadCount("f1"));
            svc.ReceiveIncoming("f1", "Ahmet", new FriendChatPayload { text = "Masa açalım mı?", senderName = "Ahmet" });
            Assert.AreEqual(0, svc.UnreadCount("f1"));
            Assert.AreEqual(3, svc.GetMessages("f1").Count);
        }

        [Test]
        public void RoomInviteNormalizesCodeAndSerializesRoundTrip()
        {
            var transport = new MockTransport();
            var svc = new MessagingService(transport, persist: false);

            string err = svc.SendRoomInviteAsync("f2", "Mehmet", "Kutay", "  k7m 2p9 ", "Türk Daması").GetAwaiter().GetResult();
            Assert.IsNull(err);
            Assert.AreEqual(1, transport.Sent.Count);
            Assert.AreEqual("K7M2P9", transport.Sent[0].payload.roomCode);
            Assert.AreEqual("Türk Daması", transport.Sent[0].payload.gameName);

            var msgs = svc.GetMessages("f2");
            Assert.AreEqual(1, msgs.Count);
            Assert.True(msgs[0].HasRoomInvite);
            Assert.AreEqual("K7M2P9", msgs[0].roomCode);

            // JSON kalıcılık döngüsü
            string json = svc.Serialize();
            var restored = new MessagingService(transport, persist: false, initial: MessagingService.Deserialize(json));
            Assert.AreEqual(1, restored.GetMessages("f2").Count);
            Assert.AreEqual("K7M2P9", restored.GetMessages("f2")[0].roomCode);
        }

        [Test]
        public void OfflineOrEmptySendReturnsTurkishError()
        {
            var transport = new MockTransport { IsReady = false };
            var svc = new MessagingService(transport, persist: false);

            Assert.IsNotNull(svc.SendTextAsync("f1", "Ali", "Ben", "   ").GetAwaiter().GetResult());
            Assert.IsNotNull(svc.SendTextAsync("f1", "Ali", "Ben", "Merhaba").GetAwaiter().GetResult());
            Assert.AreEqual(0, transport.Sent.Count);
        }
    }
}
