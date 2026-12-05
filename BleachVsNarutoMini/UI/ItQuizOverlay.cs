using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using BleachVsNarutoMini.Engine;
using InputManager = BleachVsNarutoMini.Engine.InputManager;

namespace BleachVsNarutoMini.UI
{
    public sealed class ItQuizOverlay : Grid
    {
        private enum QuizStage
        {
            None,
            Reading,   // 3 giây đầu chỉ đọc câu hỏi
            Answering, // 10 giây chọn và chốt đáp án
            Result     // 1.4 giây hiển thị đúng/sai trước khi tiếp tục trận đấu
        }

        private const double ReadingDuration = 3.0;
        private const double AnsweringDuration = 10.0;
        private const double ResultDuration = 1.4;

        private readonly TextBlock _topicBadgeText;
        private readonly TextBlock _playerTurnText;
        private readonly Border _timerBadge;
        private readonly TextBlock _timerText;
        private readonly TextBlock _questionText;
        private readonly Border[] _optionBorders = new Border[4];
        private readonly TextBlock[] _optionTexts = new TextBlock[4];
        private readonly TextBlock _statusBannerText;
        private readonly TextBlock _controlsHintText;

        private QuizStage _stage = QuizStage.None;
        private ItQuestion? _currentQuestion;
        private int _selectedIndex;
        private double _stageTimer;
        private Action<bool>? _onCompleted;

        // Lưu trạng thái phím khung hình trước để chỉ bắt nhịp nhấn mới (tránh trôi chọn quá nhanh)
        private bool _upWasDown;
        private bool _downWasDown;
        private bool _confirmWasDown;

        public bool IsOpen => Visibility == Visibility.Visible && _stage != QuizStage.None;

        public ItQuizOverlay()
        {
            Visibility = Visibility.Collapsed;
            Background = new SolidColorBrush(Color.FromArgb(195, 10, 10, 16));
            IsHitTestVisible = false;
            Panel.SetZIndex(this, 20);

            var font = new FontFamily("Bahnschrift, Segoe UI");

            // Khung thẻ chính ở giữa màn hình
            var card = new Border
            {
                Width = 680,
                Padding = new Thickness(26, 22, 26, 22),
                Background = new SolidColorBrush(Color.FromRgb(24, 21, 30)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(0xFF, 0xC1, 0x07)),
                BorderThickness = new Thickness(2.5),
                CornerRadius = new CornerRadius(14),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };

            var stack = new StackPanel();

            // 1. Hàng tiêu đề: Chủ đề IT + Lượt người chơi + Đồng hồ đếm ngược
            var topRow = new Grid { Margin = new Thickness(0, 0, 0, 14) };
            topRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            topRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            topRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            _topicBadgeText = new TextBlock
            {
                Text = "OOP",
                FontFamily = font,
                FontSize = 13,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(Color.FromRgb(24, 21, 30))
            };
            var topicBadge = new Border
            {
                Padding = new Thickness(10, 4, 10, 4),
                Background = new SolidColorBrush(Color.FromRgb(0xFF, 0xCA, 0x28)),
                CornerRadius = new CornerRadius(6),
                VerticalAlignment = VerticalAlignment.Center,
                Child = _topicBadgeText
            };
            Grid.SetColumn(topicBadge, 0);
            topRow.Children.Add(topicBadge);

            _playerTurnText = new TextBlock
            {
                Text = "LƯỢT CỦA PLAYER 1",
                FontFamily = font,
                FontSize = 15,
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.White,
                Margin = new Thickness(12, 0, 12, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(_playerTurnText, 1);
            topRow.Children.Add(_playerTurnText);

            _timerText = new TextBlock
            {
                Text = "📖 ĐỌC ĐỀ: 3s",
                FontFamily = font,
                FontSize = 14,
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.White
            };
            _timerBadge = new Border
            {
                Padding = new Thickness(12, 5, 12, 5),
                Background = new SolidColorBrush(Color.FromRgb(0x1E, 0x88, 0xE5)),
                CornerRadius = new CornerRadius(8),
                VerticalAlignment = VerticalAlignment.Center,
                Child = _timerText
            };
            Grid.SetColumn(_timerBadge, 2);
            topRow.Children.Add(_timerBadge);

            stack.Children.Add(topRow);

            // 2. Nội dung câu hỏi
            _questionText = new TextBlock
            {
                Text = "",
                FontFamily = font,
                FontSize = 19,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(Color.FromRgb(0xFF, 0xF8, 0xE1)),
                TextWrapping = TextWrapping.Wrap,
                LineHeight = 27,
                Margin = new Thickness(0, 2, 0, 16)
            };
            stack.Children.Add(_questionText);

            // 3. Bốn ô đáp án A, B, C, D
            for (int i = 0; i < 4; i++)
            {
                var optText = new TextBlock
                {
                    FontFamily = font,
                    FontSize = 15.5,
                    FontWeight = FontWeights.Medium,
                    Foreground = Brushes.White,
                    TextWrapping = TextWrapping.Wrap
                };

                var optBorder = new Border
                {
                    Margin = new Thickness(0, 0, 0, 9),
                    Padding = new Thickness(14, 10, 14, 10),
                    Background = new SolidColorBrush(Color.FromRgb(36, 33, 46)),
                    BorderBrush = new SolidColorBrush(Color.FromRgb(72, 68, 90)),
                    BorderThickness = new Thickness(1.5),
                    CornerRadius = new CornerRadius(8),
                    Child = optText
                };

                _optionTexts[i] = optText;
                _optionBorders[i] = optBorder;
                stack.Children.Add(optBorder);
            }

            // 4. Dòng thông báo kết quả / hướng dẫn phím bấm
            _statusBannerText = new TextBlock
            {
                Text = "",
                FontFamily = font,
                FontSize = 16,
                FontWeight = FontWeights.Bold,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 6, 0, 4),
                Visibility = Visibility.Collapsed
            };
            stack.Children.Add(_statusBannerText);

            _controlsHintText = new TextBlock
            {
                Text = "⏳ Đang trong 3 giây đọc câu hỏi...",
                FontFamily = font,
                FontSize = 13,
                Foreground = new SolidColorBrush(Color.FromRgb(185, 182, 200)),
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 6, 0, 0)
            };
            stack.Children.Add(_controlsHintText);

            card.Child = stack;
            Children.Add(card);
        }

        public void ShowQuestion(ItQuestion question, string collectorName, Action<bool> onCompleted)
        {
            _currentQuestion = question;
            _onCompleted = onCompleted;
            _selectedIndex = 0;
            _stage = QuizStage.Reading;
            _stageTimer = ReadingDuration;

            _topicBadgeText.Text = question.Topic;
            _playerTurnText.Text = $"🧠 THỬ THÁCH IT — {collectorName.ToUpper()}";
            _questionText.Text = question.Question;

            _statusBannerText.Visibility = Visibility.Collapsed;
            _controlsHintText.Text = "⏳ Đọc kỹ câu hỏi trong 3 giây trước khi mở khóa chọn đáp án...";

            SyncKeySnapshot();
            RefreshOptionVisuals(revealAnswer: false, isCorrect: false);
            UpdateTimerVisual();

            Visibility = Visibility.Visible;
        }

        public void ForceClose()
        {
            _stage = QuizStage.None;
            _currentQuestion = null;
            _onCompleted = null;
            Visibility = Visibility.Collapsed;
        }

        public void Update(double dt)
        {
            if (!IsOpen || _currentQuestion == null)
                return;

            if (_stage == QuizStage.Reading)
            {
                _stageTimer -= dt;
                UpdateTimerVisual();

                if (_stageTimer <= 0)
                {
                    _stage = QuizStage.Answering;
                    _stageTimer = AnsweringDuration;
                    _controlsHintText.Text = "🎮 W / S hoặc ↑ / ↓ : Chọn đáp án   •   J hoặc 1 : Chốt đáp án";

                    // Chụp lại trạng thái phím ngay lúc chuyển pha để tránh nuốt phím bấm sớm
                    SyncKeySnapshot();
                    RefreshOptionVisuals(revealAnswer: false, isCorrect: false);
                    UpdateTimerVisual();
                }
                return;
            }

            if (_stage == QuizStage.Answering)
            {
                HandleSelectionInput();

                // Nếu người chơi vừa bấm chốt đáp án trong HandleSelectionInput thì dừng đếm giờ
                if (_stage != QuizStage.Answering)
                    return;

                _stageTimer -= dt;
                UpdateTimerVisual();

                if (_stageTimer <= 0)
                {
                    // Hết 10 giây mà chưa chốt -> tính là trả lời sai
                    SubmitAnswer(timedOut: true);
                }
                return;
            }

            if (_stage == QuizStage.Result)
            {
                _stageTimer -= dt;
                if (_stageTimer <= 0)
                {
                    bool passed = _statusBannerText.Text.StartsWith("✅");
                    var callback = _onCompleted;
                    ForceClose();
                    callback?.Invoke(passed);
                }
            }
        }

        private void HandleSelectionInput()
        {
            bool upDown = InputManager.IsKeyDown(Key.W) || InputManager.IsKeyDown(Key.Up);
            bool downDown = InputManager.IsKeyDown(Key.S) || InputManager.IsKeyDown(Key.Down);
            bool confirmDown = InputManager.IsKeyDown(Key.J) || InputManager.IsKeyDown(Key.D1) || InputManager.IsKeyDown(Key.NumPad1);

            bool upPressed = upDown && !_upWasDown;
            bool downPressed = downDown && !_downWasDown;
            bool confirmPressed = confirmDown && !_confirmWasDown;

            _upWasDown = upDown;
            _downWasDown = downDown;
            _confirmWasDown = confirmDown;

            if (upPressed)
            {
                _selectedIndex = (_selectedIndex + 3) % 4;
                RefreshOptionVisuals(revealAnswer: false, isCorrect: false);
            }
            else if (downPressed)
            {
                _selectedIndex = (_selectedIndex + 1) % 4;
                RefreshOptionVisuals(revealAnswer: false, isCorrect: false);
            }

            if (confirmPressed)
            {
                SubmitAnswer(timedOut: false);
            }
        }

        private void SubmitAnswer(bool timedOut)
        {
            if (_currentQuestion == null) return;

            bool isCorrect = !timedOut && _selectedIndex == _currentQuestion.CorrectIndex;
            _stage = QuizStage.Result;
            _stageTimer = ResultDuration;

            RefreshOptionVisuals(revealAnswer: true, isCorrect: isCorrect);

            _timerBadge.Background = isCorrect
                ? new SolidColorBrush(Color.FromRgb(0x2E, 0x7D, 0x32))
                : new SolidColorBrush(Color.FromRgb(0xC6, 0x28, 0x28));
            _timerText.Text = isCorrect ? "CHÍNH XÁC!" : (timedOut ? "HẾT GIỜ!" : "SAI RỒI!");

            _statusBannerText.Text = isCorrect
                ? "✅ TRẢ LỜI ĐÚNG! ĐỐI THỦ BỊ TRỪ 55 HP!"
                : (timedOut ? "⏰ HẾT 10 GIÂY! BẠN BỊ TRỪ 45 HP!" : "❌ ĐÁP ÁN CHƯA ĐÚNG! BẠN BỊ TRỪ 45 HP!");
            _statusBannerText.Foreground = isCorrect
                ? new SolidColorBrush(Color.FromRgb(0x69, 0xF0, 0xAE))
                : new SolidColorBrush(Color.FromRgb(0xFF, 0x8A, 0x80));
            _statusBannerText.Visibility = Visibility.Visible;
            _controlsHintText.Text = "Trận đấu sẽ tiếp tục ngay...";
        }

        private void UpdateTimerVisual()
        {
            int sec = Math.Max(1, (int)Math.Ceiling(_stageTimer));
            if (_stage == QuizStage.Reading)
            {
                _timerBadge.Background = new SolidColorBrush(Color.FromRgb(0x1E, 0x88, 0xE5));
                _timerText.Text = $"📖 ĐỌC ĐỀ: {sec}s";
            }
            else if (_stage == QuizStage.Answering)
            {
                _timerBadge.Background = sec <= 3
                    ? new SolidColorBrush(Color.FromRgb(0xE5, 0x39, 0x35))
                    : new SolidColorBrush(Color.FromRgb(0xF5, 0x7C, 0x00));
                _timerText.Text = $"⏱️ TRẢ LỜI: {sec}s";
            }
        }

        private void RefreshOptionVisuals(bool revealAnswer, bool isCorrect)
        {
            if (_currentQuestion == null) return;
            char[] letters = { 'A', 'B', 'C', 'D' };

            for (int i = 0; i < 4; i++)
            {
                bool isSelected = i == _selectedIndex;
                string prefix = (_stage == QuizStage.Answering && isSelected) ? "▶ " : "    ";
                _optionTexts[i].Text = $"{prefix}{letters[i]}. {_currentQuestion.Options[i]}";

                if (revealAnswer)
                {
                    if (i == _currentQuestion.CorrectIndex)
                    {
                        _optionBorders[i].Background = new SolidColorBrush(Color.FromArgb(140, 46, 125, 50));
                        _optionBorders[i].BorderBrush = new SolidColorBrush(Color.FromRgb(0x69, 0xF0, 0xAE));
                    }
                    else if (isSelected && !isCorrect)
                    {
                        _optionBorders[i].Background = new SolidColorBrush(Color.FromArgb(140, 198, 40, 40));
                        _optionBorders[i].BorderBrush = new SolidColorBrush(Color.FromRgb(0xFF, 0x8A, 0x80));
                    }
                    else
                    {
                        _optionBorders[i].Background = new SolidColorBrush(Color.FromRgb(30, 28, 38));
                        _optionBorders[i].BorderBrush = new SolidColorBrush(Color.FromRgb(60, 57, 74));
                    }
                }
                else if (_stage == QuizStage.Reading)
                {
                    _optionBorders[i].Background = new SolidColorBrush(Color.FromRgb(30, 28, 38));
                    _optionBorders[i].BorderBrush = new SolidColorBrush(Color.FromRgb(60, 57, 74));
                    _optionTexts[i].Foreground = new SolidColorBrush(Color.FromRgb(210, 208, 222));
                }
                else
                {
                    // Pha Answering: làm nổi bật đáp án đang được trỏ tới
                    _optionTexts[i].Foreground = Brushes.White;
                    if (isSelected)
                    {
                        _optionBorders[i].Background = new SolidColorBrush(Color.FromArgb(130, 255, 193, 7));
                        _optionBorders[i].BorderBrush = new SolidColorBrush(Color.FromRgb(0xFF, 0xEA, 0x70));
                    }
                    else
                    {
                        _optionBorders[i].Background = new SolidColorBrush(Color.FromRgb(36, 33, 46));
                        _optionBorders[i].BorderBrush = new SolidColorBrush(Color.FromRgb(72, 68, 90));
                    }
                }
            }
        }

        private void SyncKeySnapshot()
        {
            _upWasDown = InputManager.IsKeyDown(Key.W) || InputManager.IsKeyDown(Key.Up);
            _downWasDown = InputManager.IsKeyDown(Key.S) || InputManager.IsKeyDown(Key.Down);
            _confirmWasDown = InputManager.IsKeyDown(Key.J) || InputManager.IsKeyDown(Key.D1) || InputManager.IsKeyDown(Key.NumPad1);
        }
    }
}