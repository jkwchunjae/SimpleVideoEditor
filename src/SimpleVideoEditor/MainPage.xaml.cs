namespace SimpleVideoEditor;

public partial class MainPage : ContentPage
{
	public MainPage(EditorViewModel viewModel)
	{
		InitializeComponent();
		BindingContext = viewModel;
	}
}
