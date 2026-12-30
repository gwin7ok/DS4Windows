/*
DS4Windows
Copyright (C) 2023  Travis Nickles

This program is free software: you can redistribute it and/or modify
it under the terms of the GNU General Public License as published by
the Free Software Foundation, either version 3 of the License, or
(at your option) any later version.

This program is distributed in the hope that it will be useful,
but WITHOUT ANY WARRANTY; without even the implied warranty of
MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
GNU General Public License for more details.

You should have received a copy of the GNU General Public License
along with this program.  If not, see <https://www.gnu.org/licenses/>.
*/

using System.Windows.Controls;
using DS4Windows.UI.ViewModels;

namespace DS4Windows.UI
{
    /// <summary>
    /// Interaction logic for AxialStickUserControl.xaml
    /// </summary>
    public partial class AxialStickUserControl : UserControl
    {
        private AxialStickControlViewModel? axialVM;
        public AxialStickControlViewModel AxialVM
        {
            get => axialVM!;   // 画面を作ったときに、必ず作られる
        }

        /// <summary>軸別デッドゾーンの値が変更されたときに発生する（応答カーブプレビュー更新用）。</summary>
        public event System.EventHandler? ParametersChanged;

        public AxialStickUserControl()
        {
            InitializeComponent();
        }

        public void UseDevice(AxialStickControlViewModel viewModel)
        {
            if (axialVM != null)
            {
                axialVM.ParametersChanged -= AxialVM_ParametersChanged;
            }

            axialVM = viewModel ?? throw new System.ArgumentNullException(nameof(viewModel));
            axialVM.ParametersChanged += AxialVM_ParametersChanged;
            mainGrid.DataContext = axialVM;
            ParametersChanged?.Invoke(this, System.EventArgs.Empty);
        }

        public void UnregisterDataContext()
        {
            if (axialVM != null)
            {
                axialVM.ParametersChanged -= AxialVM_ParametersChanged;
            }

            mainGrid.DataContext = null;
        }

        private void AxialVM_ParametersChanged(object? sender, System.EventArgs e)
        {
            ParametersChanged?.Invoke(this, System.EventArgs.Empty);
        }
    }
}
