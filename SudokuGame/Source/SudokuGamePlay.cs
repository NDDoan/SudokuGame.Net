using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SudokuGame.Source
{
    public class SudokuGamePlay
    {
        // Bảng đã giải hoàn chỉnh
        private int[,] solutionBoard;
        // Bảng câu đố ban đầu (dùng để xác định các ô cố định)
        private int[,] initialPuzzleBoard;
        private int[,] currentBoard;
        private SudokuGenerator generator;
        private Stopwatch stopwatch;

        // Theo dõi trạng thái của mỗi ô để chống farm điểm
        private CellStatus[,] cellState = new CellStatus[9, 9];

        // Theo dõi trạng thái hoàn thành và tính điểm thưởng (CHỐNG TÁI CỘNG ĐIỂM)
        private bool[] rowCompleted = new bool[9];
        private bool[] colCompleted = new bool[9];
        private bool[] blockCompleted = new bool[9];

        // Theo dõi số lần xuất hiện của các số (1-9)
        private int[] numberCounts = new int[10]; // Dùng index 1-9

        public int Score { get; private set; }
        public int TotalSeconds { get; set; }

        public int[,] CurrentBoard => currentBoard;
        public int[,] InitialPuzzleBoard => initialPuzzleBoard;
        public long ElapsedTimeInSeconds => TotalSeconds;

        public SudokuGamePlay()
        {
            generator = new SudokuGenerator();
            stopwatch = new Stopwatch();
        }

        public void NewGame(int difficulty)
        {
            generator.GenerateBoard();
            solutionBoard = (int[,])generator.GetBoard().Clone();

            generator.MakePuzzle(difficulty);

            initialPuzzleBoard = (int[,])generator.GetBoard().Clone();
            currentBoard = (int[,])initialPuzzleBoard.Clone();

            // KHỞI TẠO ĐIỂM SỐ VÀ THỜI GIAN
            Score = 0;
            TotalSeconds = 0;

            // Khởi tạo trạng thái ô và trạng thái thưởng khu vực
            for (int i = 0; i < 9; i++)
            {
                // Tối ưu hóa: Chỉ cần khởi tạo mảng 9 phần tử một lần
                rowCompleted[i] = false;
                colCompleted[i] = false;
                blockCompleted[i] = false;

                for (int j = 0; j < 9; j++)
                {
                    cellState[i, j] = initialPuzzleBoard[i, j] != 0 ? CellStatus.Original : CellStatus.Empty;
                }
            }

            // Khởi tạo và đếm số lượng ban đầu
            UpdateNumberCounts();

            stopwatch.Restart();
        }

        // PHƯƠNG THỨC CỘNG/TRỪ ĐIỂM CÔNG KHAI
        public void AddScore(int amount)
        {
            Score += amount;
            if (Score < 0) Score = 0;
        }

        public bool IsOriginalCell(int row, int col)
        {
            return initialPuzzleBoard[row, col] != 0;
        }

        public bool MakeMove(int row, int col, int value)
        {
            if (IsOriginalCell(row, col))
            {
                return false;
            }
            currentBoard[row, col] = value;
            return true;
        }

        public bool IsSolved()
        {
            for (int row = 0; row < 9; row++)
            {
                for (int col = 0; col < 9; col++)
                {
                    if (currentBoard[row, col] != solutionBoard[row, col])
                    {
                        return false;
                    }
                }
            }
            stopwatch.Stop();
            return true;
        }

        // PHƯƠNG THỨC HỖ TRỢ GIẢI (SOLVE)
        public void Solve()
        {
            currentBoard = (int[,])solutionBoard.Clone();

            // Đảm bảo trạng thái thưởng được reset khi giải
            for (int i = 0; i < 9; i++)
            {
                rowCompleted[i] = true; // Giải xong thì tất cả đều True
                colCompleted[i] = true;
                blockCompleted[i] = true;
            }
        }

        public void ResetBoard()
        {
            currentBoard = (int[,])initialPuzzleBoard.Clone();
        }

        public int GetHint(int row, int col)
        {
            return solutionBoard[row, col];
        }

        // Cập nhật trạng thái ô
        public CellStatus GetCellStatus(int row, int col) => cellState[row, col];
        public void SetCellStatus(int row, int col, CellStatus status) => cellState[row, col] = status;

        // --- LOGIC TÍNH ĐIỂM VÀ CHỐNG FARM ĐIỂM Ô ---
        public int CheckAndScoreMove(int row, int col, int value)
        {
            if (IsOriginalCell(row, col)) return 0;

            currentBoard[row, col] = value;
            CellStatus oldStatus = cellState[row, col];
            int scoreChange = 0;

            if (value == 0) // Xóa ô (Empty)
            {
                // Chỉ reset trạng thái nếu nó chưa phải là Correct (điểm đã cộng)
                if (oldStatus != CellStatus.Correct)
                {
                    cellState[row, col] = CellStatus.Empty;
                }
            }
            else if (value == solutionBoard[row, col]) // Nhập ĐÚNG
            {
                // CHỈ CỘNG ĐIỂM KHI CHUYỂN TỪ (Empty/Incorrect) SANG Correct
                if (oldStatus != CellStatus.Correct)
                {
                    scoreChange = 500;
                    AddScore(scoreChange);
                }
                cellState[row, col] = CellStatus.Correct;
            }
            else // Nhập SAI
            {
                // Nếu chưa ở trạng thái sai (Incorrect), trừ 100 điểm phạt
                if (oldStatus != CellStatus.Incorrect)
                {
                    scoreChange = -100;
                    AddScore(scoreChange);
                }
                // Chuyển về trạng thái Incorrect (trừ khi nó đã là Correct vĩnh viễn)
                if (oldStatus != CellStatus.Correct)
                {
                    cellState[row, col] = CellStatus.Incorrect;
                }
            }
            // TRẢ VỀ ĐIỂM THAY ĐỔI
            return scoreChange;
        }

        // --- LOGIC TÍNH ĐIỂM THƯỞNG KHU VỰC (ROW/COL/BLOCK) ---
        public int CheckAndScoreRegions(int row, int col)
        {
            int totalBonus = 0;
            const int RegionBonus = 2000;

            // 1. Kiểm tra HÀNG
            if (!rowCompleted[row] && IsRegionComplete(row, -1))
            {
                rowCompleted[row] = true;
                totalBonus += RegionBonus;
            }

            // 2. Kiểm tra CỘT
            if (!colCompleted[col] && IsRegionComplete(-1, col))
            {
                colCompleted[col] = true;
                totalBonus += RegionBonus;
            }

            // 3. Kiểm tra KHỐI (Block)
            int blockIndex = (row / 3) * 3 + (col / 3);
            if (!blockCompleted[blockIndex] && IsRegionComplete(row / 3 * 3, col / 3 * 3, true))
            {
                blockCompleted[blockIndex] = true;
                totalBonus += RegionBonus;
            }

            if (totalBonus > 0)
            {
                AddScore(totalBonus);
            }
            return totalBonus;
        }

        // Hàm hỗ trợ: Kiểm tra xem một khu vực đã hoàn thành chưa
        private bool IsRegionComplete(int row, int col, bool isBlock = false)
        {
            if (row != -1 && col == -1) // Kiểm tra Hàng (row)
            {
                for (int j = 0; j < 9; j++)
                {
                    if (currentBoard[row, j] == 0 || currentBoard[row, j] != solutionBoard[row, j])
                        return false;
                }
                return true;
            }
            else if (row == -1 && col != -1) // Kiểm tra Cột (col)
            {
                for (int i = 0; i < 9; i++)
                {
                    if (currentBoard[i, col] == 0 || currentBoard[i, col] != solutionBoard[i, col])
                        return false;
                }
                return true;
            }
            else if (isBlock) // Kiểm tra Khối (Block)
            {
                int startRow = row;
                int startCol = col;
                for (int i = 0; i < 3; i++)
                {
                    for (int j = 0; j < 3; j++)
                    {
                        int r = startRow + i;
                        int c = startCol + j;
                        if (currentBoard[r, c] == 0 || currentBoard[r, c] != solutionBoard[r, c])
                            return false;
                    }
                }
                return true;
            }
            return false;
        }

        // --- LOGIC THEO DÕI SỐ CÒN THIẾU ---

        public void UpdateNumberCounts()
        {
            // Reset số đếm
            Array.Clear(numberCounts, 0, numberCounts.Length);

            for (int i = 0; i < 9; i++)
            {
                for (int j = 0; j < 9; j++)
                {
                    int value = currentBoard[i, j];
                    // CHỈ ĐẾM VÀ TÍNH VÀO SỐ LƯỢNG KHI:
                    // 1. Là số ban đầu (Original)
                    // 2. Là số người chơi nhập mà ĐÚNG (Correct)
                    if (cellState[i, j] == CellStatus.Original || cellState[i, j] == CellStatus.Correct)
                    {
                        if (value >= 1 && value <= 9)
                        {
                            numberCounts[value]++;
                        }
                    }
                }
            }
        }

        public int GetMissingCount(int number)
        {
            if (number < 1 || number > 9) return 0;
            // Số còn thiếu = Tổng số cần có (9) - Số đã nhập (numberCounts)
            return 9 - numberCounts[number];
        }
    }
}