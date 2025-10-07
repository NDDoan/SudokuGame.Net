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
        // Bảng đã giải hoàn chỉnh (dùng để kiểm tra đúng/sai và gợi ý)
        private int[,] solutionBoard;
        // Bảng câu đố ban đầu (dùng để xác định các ô cố định)
        private int[,] initialPuzzleBoard;
        private int[,] currentBoard;
        private SudokuGenerator generator;
        private Stopwatch stopwatch;

        public int[,] CurrentBoard => currentBoard;
        public int[,] InitialPuzzleBoard => initialPuzzleBoard; // Bảng câu đố ban đầu
        public long ElapsedTimeInSeconds => stopwatch.Elapsed.Seconds;

        public SudokuGamePlay()
        {
            generator = new SudokuGenerator();
            stopwatch = new Stopwatch();
        }

        public void NewGame(int difficulty)
        {
            // B1: Tạo bảng đã giải đầy đủ (Solution)
            generator.GenerateBoard();
            solutionBoard = (int[,])generator.GetBoard().Clone();

            // B2: Tạo Câu đố (xóa số)
            generator.MakePuzzle(difficulty);

            // B3: Lưu Bảng Câu Đố (có ô trống)
            initialPuzzleBoard = (int[,])generator.GetBoard().Clone();

            // B4: Bảng hiện tại bắt đầu từ Bảng Câu Đố
            currentBoard = (int[,])initialPuzzleBoard.Clone();

            stopwatch.Restart();
        }

        public bool IsOriginalCell(int row, int col)
        {
            // Kiểm tra ô cố định dựa trên BẢNG CÂU ĐỐ BAN ĐẦU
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
                    // Nếu ô còn trống, hoặc giá trị hiện tại không hợp lệ theo luật Sudoku
                    if (currentBoard[row, col] == 0 || !generator.IsSafe(currentBoard, row, col, currentBoard[row, col]))
                    {
                        return false;
                    }
                }
            }
            stopwatch.Stop();
            return true;
        }

        public void ResetBoard()
        {
            currentBoard = (int[,])initialPuzzleBoard.Clone();
        }

        public int GetHint(int row, int col)
        {
            // Gợi ý luôn lấy giá trị chính xác từ bảng đã giải
            return solutionBoard[row, col];
        }
    }
}