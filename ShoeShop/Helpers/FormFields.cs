using System;
using System.Windows.Controls;

namespace ShoeShop.Helpers
{
    public static class FormFields
    {
        public static int Selected(ComboBox box)
        {
            if (!(box.SelectedValue is int))
                throw new InvalidOperationException("Выберите значение из списка.");
            return (int)box.SelectedValue;
        }

        public static string Required(TextBox box, int max)
        {
            var text = box.Text.Trim();
            if (text.Length == 0 || text.Length > max)
                throw new InvalidOperationException("Заполните обязательные поля (не более " + max + " символов).");
            return text;
        }

        public static void CommitGrid(DataGrid grid)
        {
            if (!grid.CommitEdit(DataGridEditingUnit.Cell, true) ||
                !grid.CommitEdit(DataGridEditingUnit.Row, true))
                throw new InvalidOperationException("Исправьте строки таблицы.");
        }
    }
}
