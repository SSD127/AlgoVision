using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Grid;

namespace AlgoVision.UI.Components;

public static class GridColumns
{
    /// <summary>Shows only the given fields, in this order, with Turkish captions.</summary>
    public static void ShowColumns(this GridView view, params (string Field, string Caption, int Width)[] columns)
    {
        view.OptionsView.ShowGroupPanel = false;
        view.PopulateColumns();
        foreach (GridColumn column in view.Columns) column.Visible = false;
        for (int i = 0; i < columns.Length; i++)
        {
            var column = view.Columns[columns[i].Field];
            column.Caption = columns[i].Caption;
            column.Width = columns[i].Width;
            column.VisibleIndex = i;
        }
    }
}
