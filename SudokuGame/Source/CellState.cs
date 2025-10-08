using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SudokuGame.Source
{
    public enum CellStatus
    {
        Original = 0, // Ô cố định ban đầu
        Empty = 1,    // Ô người chơi chưa nhập
        Incorrect = 2,// Ô người chơi nhập sai
        Correct = 3   // Ô người chơi nhập đúng (đã được tính điểm)
    }
}
