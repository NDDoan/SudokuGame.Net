using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using Microsoft.VisualBasic;
using SudokuGame.Source;
using FontAwesome.WPF;

namespace SudokuGame
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private SudokuGamePlay game;
        private TextBox[,] sudokuCells = new TextBox[9, 9];
        private DispatcherTimer timer;
        private bool isPaused = false;
        private TextBlock[,] missingNumberBlocks = new TextBlock[3, 3];

        // MediaPlayer duy nhất để xử lý tất cả âm thanh
        private MediaPlayer soundPlayer = new MediaPlayer();

        // Theo dõi trạng thái hoàn thành của từng số (1-9)
        private bool[] numberGoalCompleted = new bool[10]; // Dùng index 1-9

        public MainWindow()
        {
            InitializeComponent();
            game = new SudokuGamePlay();
            InitializeGrid();
            InitializeMissingNumbersGrid();

            timer = new DispatcherTimer();
            timer.Interval = TimeSpan.FromSeconds(1);
            timer.Tick += Timer_Tick;

            PromptDifficulty();
        }

        // --- KHỞI TẠO VÀ LÀM SẠCH GIAO DIỆN ---
        private void InitializeGrid()
        {
            if (SudokuMainGrid == null) return;
            SudokuMainGrid.Children.Clear();

            for (int i = 0; i < 9; i++)
            {
                for (int j = 0; j < 9; j++)
                {
                    var cell = new TextBox();
                    cell.Style = (Style)this.FindResource("SudokuCell");

                    Thickness borderThickness = new Thickness(1);
                    if (i % 3 == 0) borderThickness.Top = 3;
                    if (j % 3 == 0) borderThickness.Left = 3;
                    if (i == 8) borderThickness.Bottom = 3;
                    if (j == 8) borderThickness.Right = 3;

                    cell.BorderThickness = borderThickness;
                    cell.BorderBrush = Brushes.Black;

                    Grid.SetRow(cell, i);
                    Grid.SetColumn(cell, j);

                    cell.PreviewTextInput += Cell_PreviewTextInput;
                    cell.TextChanged += Cell_TextChanged;
                    cell.GotFocus += Cell_GotFocus;
                    cell.LostFocus += Cell_LostFocus;

                    SudokuMainGrid.Children.Add(cell);
                    sudokuCells[i, j] = cell;
                }
            }
        }

        private void InitializeMissingNumbersGrid()
        {
            for (int i = 0; i < 9; i++)
            {
                int row = i / 3;
                int col = i % 3;
                int number = i + 1;

                var block = new TextBlock
                {
                    Text = $"{number}: 9",
                    FontSize = 18,
                    FontWeight = FontWeights.Bold,
                    Margin = new Thickness(5),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };

                Grid.SetRow(block, row);
                Grid.SetColumn(block, col);
                MissingNumbersGrid.Children.Add(block);
                missingNumberBlocks[row, col] = block;
            }
        }

        private void UpdateUI()
        {
            for (int i = 0; i < 9; i++)
            {
                for (int j = 0; j < 9; j++)
                {
                    var cell = sudokuCells[i, j];
                    int value = game.CurrentBoard[i, j];

                    if (game.IsOriginalCell(i, j))
                    {
                        cell.Text = game.InitialPuzzleBoard[i, j].ToString();
                        cell.IsReadOnly = true;
                        cell.FontWeight = FontWeights.Bold;
                        cell.Foreground = Brushes.Black;
                        cell.Background = Brushes.LightGray;
                    }
                    else
                    {
                        cell.Text = (value != 0) ? value.ToString() : string.Empty;
                        cell.IsReadOnly = false;
                        cell.FontWeight = FontWeights.Normal;
                        // Màu mặc định khi ô trống
                        cell.Foreground = Brushes.Gray;
                        cell.Background = Brushes.White;

                        // Nếu đã có giá trị, đặt màu dựa trên tính đúng/sai
                        if (value != 0)
                        {
                            if (value == game.GetHint(i, j))
                            {
                                cell.Foreground = Brushes.Blue;
                            }
                            else
                            {
                                cell.Foreground = Brushes.Red;
                            }
                        }
                    }
                }
            }
        }

        // --- LOGIC CHƠI GAME VÀ TÍNH ĐIỂM ---
        private void PromptDifficulty()
        {
            string input = Interaction.InputBox(
                "Chọn độ khó (1: Dễ, 2: Thường, 3: Khó, 4: Cực khó):",
                "Bắt đầu trò chơi mới",
                "2"
            );

            if (int.TryParse(input, out int difficulty) && difficulty >= 1 && difficulty <= 4)
            {
                NewGame(difficulty);
            }
            else if (!string.IsNullOrEmpty(input))
            {
                MessageBox.Show("Độ khó không hợp lệ. Mặc định là Thường (2).");
                NewGame(2);
            }
            else
            {
                // Xử lý khi người dùng nhấn Cancel hoặc đóng hộp thoại
                if (game.CurrentBoard.Cast<int>().All(v => v == 0))
                {
                    // Nếu chưa có game nào được khởi tạo (lần đầu mở app và Cancel)
                    NewGame(2);
                }
            }
        }

        private void NewGame(int difficulty)
        {
            game.NewGame(difficulty);
            UpdateUI();

            Array.Clear(numberGoalCompleted, 0, numberGoalCompleted.Length);

            UpdateMissingNumbersUI();
            timer.Start();
            ScoreTextBlock.Text = "0";
            TimeTextBlock.Text = "00:00";
            isPaused = false;
            OverlayBorder.Visibility = Visibility.Collapsed;
        }

        private void Cell_TextChanged(object sender, TextChangedEventArgs e)
        {
            var cell = (TextBox)sender;
            if (!cell.IsFocused || cell.IsReadOnly || isPaused) return;

            var row = Grid.GetRow(cell);
            var col = Grid.GetColumn(cell);

            int value = 0;
            if (int.TryParse(cell.Text, out int tempValue) && tempValue >= 1 && tempValue <= 9)
            {
                value = tempValue;
            }

            // 1. Gọi hàm logic và tính điểm ô (500 điểm)
            game.CheckAndScoreMove(row, col, value);

            // 2. GỌI HÀM KIỂM TRA VÀ TÍNH ĐIỂM THƯỞNG KHU VỰC (2000 điểm)
            int regionBonus = game.CheckAndScoreRegions(row, col);

            // LOGIC ÂM THANH
            if (value != 0)
            {
                if (value == game.GetHint(row, col))
                {
                    PlaySound("villager-trade.mp3"); // Nhập đúng
                }
                else
                {
                    PlaySound("villager-say.mp3"); // Nhập sai
                }
            }

            if (regionBonus > 0)
            {
                PlaySound("levelup.mp3"); // Hoàn thành khu vực
            }

            // Cập nhật giao diện số còn thiếu
            UpdateMissingNumbersUI();

            // Cập nhật màu sắc ô
            if (value == 0) // Xóa ô
            {
                cell.Foreground = Brushes.Gray;
            }
            else if (value == game.GetHint(row, col)) // ĐÚNG
            {
                cell.Foreground = Brushes.Blue;
            }
            else // SAI
            {
                cell.Foreground = Brushes.Red;
            }

            ScoreTextBlock.Text = game.Score.ToString();

            if (game.IsSolved())
            {
                ShowWinMessage();
            }
        }

        // --- CÁC HÀM XỬ LÝ SỰ KIỆN GIAO DIỆN KHÁC ---

        private void Cell_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            if (isPaused)
            {
                e.Handled = true;
                return;
            }

            // Kiểm tra chỉ được nhập 1-9
            if (!char.IsDigit(e.Text, 0) || e.Text == "0" || (sender as TextBox).Text.Length > 0)
            {
                e.Handled = true;
                return;
            }

            // LOGIC MỚI: Cấm nhập số đã đủ 9 lần
            if (int.TryParse(e.Text, out int value))
            {
                if (game.GetMissingCount(value) == 0)
                {
                    // Nếu số này đã đủ 9 lần, chặn nhập
                    e.Handled = true;
                }
            }
        }

        private void Timer_Tick(object sender, EventArgs e)
        {
            game.TotalSeconds++;
            TimeTextBlock.Text = TimeSpan.FromSeconds(game.TotalSeconds).ToString(@"mm\:ss");
        }

        private void PauseButton_Click(object sender, RoutedEventArgs e)
        {
            isPaused = !isPaused;

            if (isPaused)
            {
                timer.Stop();
                OverlayBorder.Background = new SolidColorBrush(Colors.White);
                OverlayBorder.Visibility = Visibility.Visible;

                PauseIcon.Icon = FontAwesomeIcon.Play;
                PauseText.Text = "Tiếp tục";
                ClearHighlights();
            }
            else
            {
                timer.Start();
                OverlayBorder.Visibility = Visibility.Collapsed;

                PauseIcon.Icon = FontAwesomeIcon.Pause;
                PauseText.Text = "Tạm dừng";
            }
        }

        private void CheckButton_Click(object sender, RoutedEventArgs e)
        {
            if (isPaused) return;
            if (game.IsSolved())
            {
                ShowWinMessage();
            }
            else
            {
                MessageBox.Show("Chưa giải được! Vui lòng kiểm tra lại các ô bị đánh dấu đỏ hoặc còn trống.", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void HintButton_Click(object sender, RoutedEventArgs e)
        {
            if (isPaused) return;

            for (int i = 0; i < 9; i++)
            {
                for (int j = 0; j < 9; j++)
                {
                    if (!game.IsOriginalCell(i, j) && game.CurrentBoard[i, j] == 0)
                    {
                        int hintValue = game.GetHint(i, j);
                        if (hintValue != 0)
                        {
                            // Thực hiện động tác, tính điểm và trừ phạt
                            game.CheckAndScoreMove(i, j, hintValue);
                            sudokuCells[i, j].Text = hintValue.ToString();
                            sudokuCells[i, j].Foreground = Brushes.Green; // Gợi ý màu xanh lá
                            game.AddScore(-500); // Trừ 500 điểm phạt khi dùng gợi ý
                            ScoreTextBlock.Text = game.Score.ToString();

                            // Phát âm thanh gợi ý và cập nhật UI
                            PlaySound("villager-trade.mp3");
                            UpdateMissingNumbersUI();

                            // Đồng thời kiểm tra thưởng khu vực
                            game.CheckAndScoreRegions(i, j);
                            return;
                        }
                    }
                }
            }
            MessageBox.Show("Không còn ô trống nào để gợi ý!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void SolveButton_Click(object sender, RoutedEventArgs e)
        {
            if (isPaused) return;
            game.Solve();
            UpdateUI();
            UpdateMissingNumbersUI();
            timer.Stop();
            MessageBox.Show("Trò chơi đã được giải tự động.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void NewGameButton_Click(object sender, RoutedEventArgs e) => PromptDifficulty();
        private void ShowWinMessage()
        {
            timer.Stop();
            MessageBoxResult result = MessageBox.Show(
                $"Chiến thắng! Thời gian: {TimeTextBlock.Text}. Điểm số: {game.Score}\n\nBạn có muốn bắt đầu trò chơi mới không?",
                "Chiến thắng",
                MessageBoxButton.OK,
                MessageBoxImage.Information
            );

            // LOGIC: Yêu cầu chọn độ khó để bắt đầu game mới
            if (result == MessageBoxResult.OK)
            {
                PromptDifficulty(); // Khởi động lại quy trình chọn độ khó
            }
        }

        // --- CÁC HÀM HỖ TRỢ HIỂN THỊ ---

        private void Cell_GotFocus(object sender, RoutedEventArgs e)
        {
            if (isPaused) return;
            var cell = (TextBox)sender;

            int focusedRow = Grid.GetRow(cell);
            int focusedCol = Grid.GetColumn(cell);

            // Highlight hàng, cột và khối (block) của ô đang focus
            HighlightCells(Grid.GetRow(cell), Grid.GetColumn(cell), Brushes.LightCyan);

            // Highlight tất cả các số cùng giá trị
            if (int.TryParse(cell.Text, out int value) && value != 0)
            {
                HighlightSameValues(value, Brushes.LightBlue); // Màu Xanh nhạt cho giá trị
            }
        }

        private void Cell_LostFocus(object sender, RoutedEventArgs e)
        {
            ClearHighlights();
        }

        private void HighlightCells(int focusedRow, int focusedCol, Brush color)
        {
            ClearHighlights();
            for (int i = 0; i < 9; i++)
            {
                if (!game.IsOriginalCell(focusedRow, i)) sudokuCells[focusedRow, i].Background = color;
                if (!game.IsOriginalCell(i, focusedCol)) sudokuCells[i, focusedCol].Background = color;
            }

            // Highlight KHỐI (Block)
            int startRow = focusedRow / 3 * 3;
            int startCol = focusedCol / 3 * 3;

            for (int i = startRow; i < startRow + 3; i++)
            {
                for (int j = startCol; j < startCol + 3; j++)
                {
                    // Tránh ghi đè lên màu vàng của ô đang focus (sẽ được đặt sau)
                    if (i != focusedRow || j != focusedCol)
                    {
                        if (!game.IsOriginalCell(i, j))
                        {
                            // Đảm bảo khối không bị nhầm với hàng/cột đã highlight
                            sudokuCells[i, j].Background = color;
                        }
                    }
                }
            }

            // Highlight ô đang focus (Màu vàng ưu tiên)
            if (!game.IsOriginalCell(focusedRow, focusedCol))
            {
                sudokuCells[focusedRow, focusedCol].Background = Brushes.Yellow;
            }
        }

        private void ClearHighlights()
        {
            for (int i = 0; i < 9; i++)
            {
                for (int j = 0; j < 9; j++)
                {
                    if (!game.IsOriginalCell(i, j))
                    {
                        sudokuCells[i, j].Background = Brushes.White;
                    }
                    else
                    {
                        sudokuCells[i, j].Background = Brushes.LightGray;
                    }
                }
            }
        }

        private void UpdateMissingNumbersUI()
        {
            game.UpdateNumberCounts();
            for (int i = 0; i < 9; i++)
            {
                int row = i / 3;
                int col = i % 3;
                int number = i + 1;
                int missingCount = game.GetMissingCount(number);

                var block = missingNumberBlocks[row, col];
                block.Text = $"{number}: {missingCount}";

                // Kiểm tra mục tiêu hoàn thành
                if (missingCount == 0)
                {
                    block.Foreground = Brushes.Green;

                    // KÍCH HOẠT HIỆU ỨNG ÂM THANH MỚI
                    if (!numberGoalCompleted[number])
                    {
                        numberGoalCompleted[number] = true;
                        PlaySound("arrow-hit.mp3");
                    }
                }
                else
                {
                    block.Foreground = Brushes.Black;

                    // Đảm bảo trạng thái được reset nếu người chơi xóa hoặc sửa thành sai
                    numberGoalCompleted[number] = false;
                }
            }
        }

        // --- HÀM ÂM THANH ---
        private void PlaySound(string fileName)
        {
            try
            {
                // Đường dẫn tương đối từ thư mục thực thi
                string basePath = AppDomain.CurrentDomain.BaseDirectory;
                string soundPath = System.IO.Path.Combine(basePath, "Audio", "SoundEffect", fileName);
                Uri soundUri = new Uri(soundPath, UriKind.Absolute);

                // Dừng âm thanh cũ (nếu có) trước khi mở âm thanh mới
                soundPlayer.Stop();

                // Mở file mới
                soundPlayer.Open(soundUri);

                // Phát âm thanh
                soundPlayer.Play();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Lỗi phát âm thanh: {ex.Message}");
            }
        }

        private void HighlightSameValues(int value, Brush color)
        {
            for (int i = 0; i < 9; i++)
            {
                for (int j = 0; j < 9; j++)
                {
                    // LOGIC ĐÃ SỬA: Chỉ cần giá trị trùng khớp (Original hay User nhập đều được highlight)
                    if (game.CurrentBoard[i, j] == value)
                    {
                        // Đặt màu nền, nhưng tránh ghi đè lên màu vàng của ô đang focus (đã được HighlightCells xử lý)
                        if (sudokuCells[i, j].Background != Brushes.Yellow)
                        {
                            sudokuCells[i, j].Background = color;
                        }
                    }
                }
            }
        }

        private void HelpButton_Click(object sender, RoutedEventArgs e)
        {
            if (!isPaused)
            {
                PauseButton_Click(sender, e); // Kích hoạt tạm dừng game (dừng timer, hiện overlay)
            }

            string basicRules =
                "--- LUẬT CHƠI CƠ BẢN ---\n" +
                "1. Mỗi HÀNG (Row) phải chứa các số từ 1 đến 9, mỗi số một lần.\n" +
                "2. Mỗi CỘT (Column) phải chứa các số từ 1 đến 9, mỗi số một lần.\n" +
                "3. Mỗi KHỐI 3x3 (Block) phải chứa các số từ 1 đến 9, mỗi số một lần.\n" +
                "4. Khi bạn nhấp vào một ô, hàng, cột, và khối 3x3 chứa nó sẽ được highlight.\n\n" +

                "--- THÔNG TIN ĐIỂM SỐ ---\n" +
                "- **Nhập Đúng lần đầu**: +500 điểm.\n" +
                "- **Hoàn thành Hàng/Cột/Khối**: +2000 điểm.\n" +
                "- **Nhập Sai**: -100 điểm.\n" +
                "- **Dùng Gợi ý**: -100 điểm (và điền đúng số).\n\n" +

                "--- LỐI CHƠI NÂNG CAO ---\n" +
                "• **Highlight số**: Nhấp vào một ô có số, tất cả các số cùng giá trị trên bảng sẽ được làm nổi bật.\n" +
                "• **Số bị thiếu**: Ở góc dưới bên phải hiển thị số lần còn thiếu của mỗi số. Không thể nhập một số nếu nó đã hoàn thành (đủ 9 lần nhập đúng).";

            MessageBox.Show(basicRules, "Hướng dẫn Chơi Sudoku", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }
}