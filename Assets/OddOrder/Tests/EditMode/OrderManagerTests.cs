using NUnit.Framework;
using UnityEngine;

namespace OddOrder.Tests
{
    public class OrderManagerTests
    {
        private TestContent content;
        private GameObject host;
        private OrderManager orders;

        [SetUp]
        public void SetUp()
        {
            content = new TestContent();
            host = new GameObject("OrderManager Test");
            orders = host.AddComponent<OrderManager>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(host);
            content.Dispose();
        }

        [Test]
        public void AnOrder_CanOnlyBeClosedOnce()
        {
            var order = orders.CreateOrder(null, content.Soup, 30f);
            int closedEvents = 0;
            orders.OrderClosed += _ => closedEvents++;

            Assert.IsTrue(orders.TryClose(order, OrderState.Served));
            Assert.IsFalse(orders.TryClose(order, OrderState.Served));
            Assert.IsFalse(orders.TryClose(order, OrderState.Expired));
            Assert.AreEqual(1, closedEvents);
            Assert.AreEqual(OrderState.Served, order.State);
            Assert.AreEqual(0, orders.OpenOrders.Count);
        }

        [Test]
        public void ClosedOrders_IgnoreFurtherProgress()
        {
            var order = orders.CreateOrder(null, content.Soup, 30f);
            orders.TryClose(order, OrderState.Expired);
            orders.AdvanceStep(order);
            orders.AddMistake(order);
            orders.AddGarnish(order, 0.5f);
            Assert.AreEqual(0, order.StepIndex);
            Assert.AreEqual(0, order.Mistakes);
            Assert.IsFalse(order.Garnished);
        }

        [Test]
        public void Steps_AdvanceToReady_AndStopThere()
        {
            var order = orders.CreateOrder(null, content.Soup, 30f);
            for (int i = 0; i < 10; i++) orders.AdvanceStep(order);
            Assert.AreEqual(order.StepCount, order.StepIndex);
            Assert.AreEqual(OrderState.Ready, order.State);
            Assert.IsTrue(order.IsOpen);
        }

        [Test]
        public void Patience_RunsOut_ExpiresTheOrderOnce()
        {
            var order = orders.CreateOrder(null, content.Soup, 5f);
            int expired = 0, closed = 0;
            orders.OrderExpired += _ => expired++;
            orders.OrderClosed += _ => closed++;

            orders.Tick(3f);
            Assert.IsTrue(order.IsOpen);
            orders.Tick(3f);
            orders.Tick(3f);
            Assert.AreEqual(OrderState.Expired, order.State);
            Assert.AreEqual(1, expired);
            Assert.AreEqual(1, closed);
        }

        [Test]
        public void StalledOrders_DoNotLosePatience()
        {
            var order = orders.CreateOrder(null, content.Soup, 5f);
            orders.IsStalled = _ => true;
            orders.Tick(60f);
            Assert.AreEqual(5f, order.Patience, 0.0001f);
            Assert.IsTrue(order.PatienceFrozen);
            Assert.IsTrue(order.IsOpen);
        }

        [Test]
        public void DrainMultiplier_SlowsPatience()
        {
            var order = orders.CreateOrder(null, content.Soup, 10f);
            orders.PatienceDrainMultiplier = 0.5f;
            orders.Tick(4f);
            Assert.AreEqual(8f, order.Patience, 0.0001f);
        }

        [Test]
        public void Swap_MovesPatienceWithTheCustomer_AndProgressWithTheTicket()
        {
            var a = orders.CreateOrder(null, content.Soup, 10f);
            var b = orders.CreateOrder(null, content.Soup, 40f);
            orders.AdvanceStep(a);

            Assert.IsTrue(orders.SwapCustomers(a, b, true));
            Assert.AreEqual(40f, a.Patience, 0.0001f);
            Assert.AreEqual(10f, b.Patience, 0.0001f);
            Assert.AreEqual(1, a.StepIndex);
            Assert.AreEqual(0, b.StepIndex);
            Assert.IsTrue(a.Swapped && b.Swapped);
            Assert.IsFalse(orders.SwapCustomers(a, a, true));
        }

        [Test]
        public void ResetAll_CancelsEverything_AndRestoresDefaults()
        {
            var a = orders.CreateOrder(null, content.Soup, 10f);
            orders.CreateOrder(null, content.Soup, 10f);
            orders.SetActive(a);
            orders.PatienceDrainMultiplier = 0.25f;

            orders.ResetAll();
            Assert.AreEqual(0, orders.OpenOrders.Count);
            Assert.IsNull(orders.Active);
            Assert.AreEqual(OrderState.Cancelled, a.State);
            Assert.AreEqual(1f, orders.PatienceDrainMultiplier);
            Assert.IsFalse(orders.TryClose(a, OrderState.Served), "A cancelled order could still be served");
        }
    }
}
