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

        public MainWindow()
        {
            InitializeComponent();
            game = new SudokuGamePlay();
            InitializeGrid();
            timer = new DispatcherTimer();
            timer.Interval = TimeSpan.FromSeconds(1);
            timer.Tick += Timer_Tick;

            PromptDifficulty();
        }

        // --- Các hàm InitializeGrid, HighlightCells, ClearHighlights (Giữ nguyên) ---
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

        private void Cell_GotFocus(object sender, RoutedEventArgs e)
        {
            if (isPaused) return;
            var cell = (TextBox)sender;
            HighlightCells(Grid.GetRow(cell), Grid.GetColumn(cell), Brushes.LightCyan);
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
        }

        private void NewGame(int difficulty)
        {
            game.NewGame(difficulty);
            UpdateUI();
            timer.Start();
            ScoreTextBlock.Text = "0";
            TimeTextBlock.Text = "00:00";
            isPaused = false;
            OverlayBorder.Visibility = Visibility.Collapsed;
        }

        private void NewGameButton_Click(object sender, RoutedEventArgs e)
        {
            PromptDifficulty();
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
                        cell.Foreground = Brushes.Blue;
                        cell.Background = Brushes.White;
                    }
                }
            }
        }

        private void Cell_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            if (isPaused)
            {
                e.Handled = true;
                return;
            }
            if (!char.IsDigit(e.Text, 0) || e.Text == "0" || (sender as TextBox).Text.Length > 0)
            {
                e.Handled = true;
            }
        }

        private void Cell_TextChanged(object sender, TextChangedEventArgs e)
        {
            var cell = (TextBox)sender;
            if (!cell.IsFocused || cell.IsReadOnly || isPaused) return;

            var row = Grid.GetRow(cell);
            var col = Grid.GetColumn(cell);

            // Lấy giá trị HIỆN TẠI trên bảng để kiểm tra
            int currentValueOnBoard = game.CurrentBoard[row, col];

            if (int.TryParse(cell.Text, out int value) && value >= 1 && value <= 9)
            {
                game.MakeMove(row, col, value);

                bool isCorrect = game.GetHint(row, col) == value;

                if (isCorrect)
                {
                    cell.Foreground = Brushes.Blue;
                    // Cộng điểm nếu giá trị CŨ trên bảng là 0 (chưa nhập) HOẶC giá trị CŨ SAI (sửa lỗi)
                    // Ta chỉ đơn giản là cộng 500 điểm khi nhập ĐÚNG, vì logic phức tạp hơn đòi hỏi state management sâu hơn
                    if (currentValueOnBoard == 0 || game.GetHint(row, col) != currentValueOnBoard)
                    {
                        game.AddScore(500);
                    }
                }
                else
                {
                    cell.Foreground = Brushes.Red;
                    // Trừ 100 điểm khi nhập SAI
                    game.AddScore(-100);
                }
            }
            else
            {
                // Nếu xóa ô (cell.Text rỗng)
                game.MakeMove(row, col, 0);
                cell.Foreground = Brushes.Gray;
            }

            ScoreTextBlock.Text = game.Score.ToString();

            if (game.IsSolved())
            {
                ShowWinMessage();
            }
        }

        private void Timer_Tick(object sender, EventArgs e)
        {
            game.TotalSeconds++;
            TimeTextBlock.Text = TimeSpan.FromSeconds(game.TotalSeconds).ToString(@"mm\:ss");
        }

        private void ShowWinMessage()
        {
            timer.Stop();
            MessageBox.Show(
                $"Chiến thắng! Thời gian: {TimeTextBlock.Text}. Điểm số: {game.Score}",
                "Chiến thắng",
                MessageBoxButton.OK,
                MessageBoxImage.Information
            );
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

        private void PauseButton_Click(object sender, RoutedEventArgs e)
        {
            isPaused = !isPaused;

            if (isPaused)
            {
                timer.Stop();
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
                            game.MakeMove(i, j, hintValue);
                            sudokuCells[i, j].Text = hintValue.ToString();
                            sudokuCells[i, j].Foreground = Brushes.Green;
                            game.AddScore(-500);
                            ScoreTextBlock.Text = game.Score.ToString();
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
            // Dùng hàm giải của game để điền vào
            game.ResetBoard();
            UpdateUI();
        }
    }
}