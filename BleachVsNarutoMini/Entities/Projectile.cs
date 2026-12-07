using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace BleachVsNarutoMini.Entities
{
    public class Projectile : GameObject
    {
        private int _dir;
        private int _bounces;
        private readonly ScaleTransform _flip;
        private readonly string _baseFile;
        private readonly int _maxFrames;
        private readonly double _frameTime;
        private readonly bool _knockdown;
        private double _animTimer;
        private int _animFrame = 1;

        public Image Sprite { get; }
        public Fighter Owner { get; private set; }
        public int Damage { get; }
        public bool IsActive { get; private set; } = true;
        public Rect Bounds => new(X, Y, Width, Height);

        public Projectile(
            Fighter owner, string baseImage, double x, double y, double w, double h,
            double spd, int dmg, bool facingRight, int maxFrames = 5, double frameTime = 0.05, bool knockdown = false)
            : base(x, y, w, h, spd)
        {
            Owner = owner;
            Damage = dmg;
            _baseFile = baseImage;
            _maxFrames = maxFrames;
            _frameTime = frameTime;
            _knockdown = knockdown;
            _dir = facingRight ? 1 : -1;
            _flip = new ScaleTransform(_dir, 1);

            Sprite = new Image
            {
                Width = w,
                Height = h,
                RenderTransform = _flip,
                RenderTransformOrigin = new Point(0.5, 0.5)
            };
            RenderOptions.SetBitmapScalingMode(Sprite, BitmapScalingMode.NearestNeighbor);
            Sprite.Source = ImageCache.Get($"{_baseFile}{_animFrame}.png");
            Draw();
        }

        public void Update(double dt, Fighter p1, Fighter p2, IReadOnlyList<Rect> obstacles, double stageWidth, bool isRicochetActive = false)
        {
            if (!IsActive) return;

            double prevX = X;
            X += _dir * Speed * dt;

            // Xử lý phản xạ mép sân khi hiệu ứng Ricochet đang kích hoạt
            if (isRicochetActive && _bounces < 2)
            {
                if (_dir < 0 && X <= 0)
                {
                    X = 0;
                    prevX = 0;
                    _dir = 1;
                    _flip.ScaleX = 1;
                    Owner = ReferenceEquals(Owner, p1) ? p2 : p1;
                    _bounces++;
                }
                else if (_dir > 0 && X + Width >= stageWidth)
                {
                    X = stageWidth - Width;
                    prevX = X;
                    _dir = -1;
                    _flip.ScaleX = -1;
                    Owner = ReferenceEquals(Owner, p1) ? p2 : p1;
                    _bounces++;
                }
            }

            // Xác định mục tiêu sau khi đã xử lý nảy tường để không bị trễ 1 frame
            Fighter target = ReferenceEquals(Owner, p1) ? p2 : p1;

            _animTimer += dt;
            if (_animTimer >= _frameTime)
            {
                _animTimer -= _frameTime;
                _animFrame++;
                if (_animFrame > _maxFrames) _animFrame = 1;
                Sprite.Source = ImageCache.Get($"{_baseFile}{_animFrame}.png");
            }
            Draw();

            if (X < -Width || X > stageWidth + Width) { IsActive = false; return; }

            // Quét toàn bộ đoạn đường phi tiêu vừa đi qua trong frame để chống xuyên người
            double sweepLeft = Math.Min(prevX, X);
            double sweepRight = Math.Max(prevX + Width, X + Width);
            Rect sweptBounds = new(sweepLeft, Y, sweepRight - sweepLeft, Height);

            if (!target.IsDead && target.State != FighterState.Knockdown && target.State != FighterState.GetUp && sweptBounds.IntersectsWith(target.Bounds))
            {
                target.TakeDamage(Damage, _knockdown ? 0.5 : 0.3, _knockdown, X + Width / 2);
                IsActive = false;
            }
        }

        private void Draw()
        {
            Canvas.SetLeft(Sprite, X);
            Canvas.SetTop(Sprite, Y);
        }
    }
}