using System;
using System.Windows.Controls;
using BleachVsNarutoMini.Entities;

namespace BleachVsNarutoMini.Engine
{
    public class SpecialItemManager
    {
        private readonly Canvas _gameCanvas;
        private readonly double _stageWidth;
        private readonly double _groundY;
        private readonly Random _rng = new();

        private double _spawnWaitTimer;
        private double _countdownTimer;
        private int _lastShownSecond = -1;
        private bool _isCountingDown;

        public SpecialItem? ActiveItem { get; private set; }

        /// <summary>
        /// Báo cho GameWindow cập nhật chữ đếm ngược (seconds = 3, 2, 1; visible = true/false)
        /// </summary>
        public event Action<int, bool>? OnCountdownChanged;

        /// <summary>
        /// Báo cho GameWindow tạo hiệu ứng bùng nổ khi vật phẩm xuất hiện hoặc được nhặt
        /// </summary>
        public event Action<DustEffect>? OnSpawnVisualEffect;

        /// <summary>
        /// Sự kiện kích hoạt khi nhân vật chạm vào vật phẩm (dùng để hồi máu / hiện câu hỏi IT ở bước sau)
        /// </summary>
        public event Action<Fighter, SpecialItem>? OnItemCollected;

        public SpecialItemManager(Canvas gameCanvas, double stageWidth, double groundY)
        {
            _gameCanvas = gameCanvas;
            _stageWidth = stageWidth;
            _groundY = groundY;
            Reset();
        }

        public void Reset()
        {
            RemoveActiveItem();
            _isCountingDown = false;
            _countdownTimer = 0;
            _lastShownSecond = -1;
            _spawnWaitTimer = NextRandomInterval(); // Ngẫu nhiên 10 đến 15 giây
            OnCountdownChanged?.Invoke(0, false);
        }

        public void Update(double dt, Fighter p1, Fighter p2)
        {
            // 1. Nếu đang có tô mì trên sân: cập nhật hiệu ứng & kiểm tra nhân vật chạm vào
            if (ActiveItem != null)
            {
                ActiveItem.Update(dt);
                CheckPickup(p1, p2);
                return;
            }

            // 2. Giai đoạn đếm ngược 3 -> 2 -> 1 trước khi spawn
            if (_isCountingDown)
            {
                _countdownTimer -= dt;
                int sec = (int)Math.Ceiling(Math.Max(0, _countdownTimer));

                if (sec > 0 && sec != _lastShownSecond)
                {
                    _lastShownSecond = sec;
                    OnCountdownChanged?.Invoke(sec, true);
                }

                if (_countdownTimer <= 0)
                {
                    _isCountingDown = false;
                    _lastShownSecond = -1;
                    OnCountdownChanged?.Invoke(0, false);
                    SpawnRamenAtReachablePosition(p1, p2);
                }
                return;
            }

            // 3. Giai đoạn chờ ngẫu nhiên 10 - 15 giây
            _spawnWaitTimer -= dt;
            if (_spawnWaitTimer <= 0)
            {
                _isCountingDown = true;
                _countdownTimer = 3.0;
                _lastShownSecond = 3;
                OnCountdownChanged?.Invoke(3, true);
            }
        }

        private void SpawnRamenAtReachablePosition(Fighter p1, Fighter p2)
        {
            // Tránh sát mép tường hai bên (margin 95px)
            double minX = 95;
            double maxX = Math.Max(minX + 50, _stageWidth - 95 - SpecialItem.ItemWidth);

            // Lấy tâm hitbox thực tế của 2 nhân vật
            double p1CenterX = p1.Bounds.Left + p1.Bounds.Width / 2.0;
            double p2CenterX = p2.Bounds.Left + p2.Bounds.Width / 2.0;

            // Quét các điểm ứng viên trên sân (cách nhau mỗi 10px) để tìm vị trí xa cả 2 nhất
            var candidates = new System.Collections.Generic.List<(double x, double minDist)>();
            double bestMinDist = -1;

            for (double x = minX; x <= maxX; x += 10.0)
            {
                double itemCenterX = x + SpecialItem.ItemWidth / 2.0;

                double d1 = p1.IsDead ? double.MaxValue : Math.Abs(itemCenterX - p1CenterX);
                double d2 = p2.IsDead ? double.MaxValue : Math.Abs(itemCenterX - p2CenterX);
                double minDistToPlayers = Math.Min(d1, d2);

                candidates.Add((x, minDistToPlayers));
                if (minDistToPlayers > bestMinDist)
                    bestMinDist = minDistToPlayers;
            }

            // Lấy các vị trí đạt ít nhất 92% khoảng cách tối ưu (sai số ~25-35px) rồi chọn ngẫu nhiên 1 điểm
            // Giúp tô mì vừa luôn ở nơi xa/cách đều nhất, vừa không bị rớt trùng lặp y hệt 1 tọa độ mỗi lần
            double threshold = bestMinDist - 25.0;
            var bestSpots = candidates.FindAll(c => c.minDist >= threshold);
            double spawnX = bestSpots.Count > 0
                ? bestSpots[_rng.Next(bestSpots.Count)].x
                : (minX + maxX) / 2.0;

            // 55% nằm ngay trên mặt đất, 45% lơ lửng ở tầm nhảy thấp (45..115px)
            // Độ cao nhảy tối đa của nhân vật khoảng 235px -> cho phép spawn từ mặt đất lên tới 255px trên không
            double airOffset = _rng.NextDouble() < 0.30 ? 0 : _rng.Next(45, 255);
            double spawnY = _groundY - SpecialItem.ItemHeight - airOffset;

            ActiveItem = new SpecialItem(spawnX, spawnY);
            _gameCanvas.Children.Add(ActiveItem.RootVisual);

            // Hiệu ứng khói bùng lên ngay tại điểm tô mì vừa xuất hiện
            double centerX = spawnX + SpecialItem.ItemWidth / 2.0;
            double centerY = spawnY + SpecialItem.ItemHeight / 2.0;
            OnSpawnVisualEffect?.Invoke(new DustEffect(
                "Assets/effect/HieuUngNaruto/narutoHUdichchuyen", 1, 4, 0.06,
                centerX, centerY, 115, 115,
                isCenterY: true, groundOffsetY: 0, facingRight: true, zIndex: 4,
                followOwner: null, followState: FighterState.Idle, offsetX: 0, offsetY: 0, loop: false));
        }

        private void CheckPickup(Fighter p1, Fighter p2)
        {
            if (ActiveItem == null || ActiveItem.IsCollected) return;

            bool p1Hit = !p1.IsDead && p1.Bounds.IntersectsWith(ActiveItem.Bounds);
            bool p2Hit = !p2.IsDead && p2.Bounds.IntersectsWith(ActiveItem.Bounds);

            if (!p1Hit && !p2Hit) return;

            Fighter collector;
            if (p1Hit && p2Hit)
            {
                // Nếu cả 2 cùng chạm một lúc, ưu tiên người đứng gần tâm vật phẩm hơn
                double itemCenterX = ActiveItem.X + SpecialItem.ItemWidth / 2.0;
                double d1 = Math.Abs((p1.Bounds.Left + p1.Bounds.Width / 2.0) - itemCenterX);
                double d2 = Math.Abs((p2.Bounds.Left + p2.Bounds.Width / 2.0) - itemCenterX);
                collector = d1 <= d2 ? p1 : p2;
            }
            else
            {
                collector = p1Hit ? p1 : p2;
            }

            var collectedItem = ActiveItem;
            collectedItem.MarkCollected();

            // Hiệu ứng khói tan khi nhặt vật phẩm
            double cx = collectedItem.X + SpecialItem.ItemWidth / 2.0;
            double cy = collectedItem.BaseY + SpecialItem.ItemHeight / 2.0;
            OnSpawnVisualEffect?.Invoke(new DustEffect(
                "Assets/effect/HieuUngNaruto/narutoHUdichchuyen", 1, 4, 0.05,
                cx, cy, 95, 95,
                isCenterY: true, groundOffsetY: 0, facingRight: true, zIndex: 4,
                followOwner: null, followState: FighterState.Idle, offsetX: 0, offsetY: 0, loop: false));

            RemoveActiveItem();

            // Kích hoạt sự kiện nhặt đồ (bước tiếp theo sẽ gắn hồi máu / câu hỏi IT tại đây)
            OnItemCollected?.Invoke(collector, collectedItem);

            // Bắt đầu đếm lại 10 - 15s cho vật phẩm tiếp theo
            _spawnWaitTimer = NextRandomInterval();
        }

        private void RemoveActiveItem()
        {
            if (ActiveItem != null)
            {
                _gameCanvas.Children.Remove(ActiveItem.RootVisual);
                ActiveItem = null;
            }
        }

        private double NextRandomInterval() => 8.0 + _rng.NextDouble() * 4.0;
    }
}