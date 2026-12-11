using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Diagnostics;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ImageMagitek;
using Microsoft.Extensions.Logging;
using TileShop.Shared.Models;
using TileShop.Shared.Tools;
using TileShop.UI.Models;

namespace TileShop.UI.ViewModels;

/// <summary>
/// Contains View properties, primarily for Sequential Arrangers
/// </summary>
public partial class GraphicsEditorViewModel
{
    [ObservableProperty] private List<string> _codecNames = [];
    [ObservableProperty] private string _selectedCodecName;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanResizeElementWidth), nameof(CanResizeElementHeight))]
    private bool _canCodecResize;
    
    private long _fileOffset;
    public long FileOffset
    {
        get => _fileOffset;
        set
        {
            if (!IsSequentialViewMode)
                return;

            if (SetProperty(ref _fileOffset, value))
                MoveToOffset(_fileOffset);
        }
    }

    [ObservableProperty] private long _maxFileDecodingOffset;
    [ObservableProperty] private int _arrangerPageSize;

    private int _tiledArrangerWidth = 8;
    public int TiledArrangerWidth
    {
        get => _tiledArrangerWidth;
        set
        {
            if (SetProperty(ref _tiledArrangerWidth, value))
                ResizeSequentialArranger(TiledArrangerWidth, TiledArrangerHeight);
        }
    }

    private int _tiledArrangerHeight = 16;
    public int TiledArrangerHeight
    {
        get => _tiledArrangerHeight;
        set
        {
            if (SetProperty(ref _tiledArrangerHeight, value))
            {
                ResizeSequentialArranger(TiledArrangerWidth, TiledArrangerHeight);
            }
        }
    }

    private int _linearArrangerWidth = 256;
    public int LinearArrangerWidth
    {
        get => _linearArrangerWidth;
        set
        {
            if (WorkingArranger is SequentialArranger seqArr)
            {
                var preferredWidth = ((SequentialArranger)WorkingArranger).ActiveCodec.GetPreferredWidth(value);
                SetProperty(ref _linearArrangerWidth, preferredWidth);
                ChangeCodecDimensions(LinearArrangerWidth, LinearArrangerHeight);
            }
        }
    }

    private int _linearArrangerHeight = 256;
    public int LinearArrangerHeight
    {
        get => _linearArrangerHeight;
        set
        {
            if (WorkingArranger is SequentialArranger seqArr)
            {
                var preferredHeight = ((SequentialArranger)WorkingArranger).ActiveCodec.GetPreferredHeight(value);
                SetProperty(ref _linearArrangerHeight, preferredHeight);
                ChangeCodecDimensions(LinearArrangerWidth, LinearArrangerHeight);
            }
        }
    }

    [ObservableProperty] private int _arrangerWidthIncrement = 1;
    [ObservableProperty] private int _arrangerHeightIncrement = 1;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanResizeElementWidth))]
    private int _elementWidthIncrement = 1;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanResizeElementHeight))]
    private int _elementHeightIncrement = 1;

    /// <summary>Plugin codecs can fix one axis by declaring a 0 increment for it.</summary>
    public bool CanResizeElementWidth => CanCodecResize && ElementWidthIncrement > 0;
    public bool CanResizeElementHeight => CanCodecResize && ElementHeightIncrement > 0;

    private int _tiledElementWidth = 8;
    public int TiledElementWidth
    {
        get => _tiledElementWidth;
        set
        {
            var preferredWidth = ((SequentialArranger)WorkingArranger).ActiveCodec.GetPreferredWidth(value);
            if (SetProperty(ref _tiledElementWidth, preferredWidth))
                ChangeCodecDimensions(TiledElementWidth, TiledElementHeight);
        }
    }

    private int _tiledElementHeight = 8;
    public int TiledElementHeight
    {
        get => _tiledElementHeight;
        set
        {
            var preferredHeight = ((SequentialArranger)WorkingArranger).ActiveCodec.GetPreferredHeight(value);
            if (SetProperty(ref _tiledElementHeight, preferredHeight))
                ChangeCodecDimensions(TiledElementWidth, TiledElementHeight);
        }
    }

    partial void OnSelectedCodecNameChanged(string value)
    {
        if (value is not null)
            ChangeCodec();
    }
    
    [ObservableProperty] private List<TileLayout> _availableLayouts = [];
    [ObservableProperty] private TileLayout? _selectedLayout;

    private void InitializeLayouts(TileLayout current)
    {
        AvailableLayouts = SortLayouts(_elementStore.ElementLayouts.Values);
        _selectedLayout = FindOrAddLayout(current);
        OnPropertyChanged(nameof(SelectedLayout));
    }

    private TileLayout FindOrAddLayout(TileLayout layout)
    {
        if (AvailableLayouts.FirstOrDefault(x => TileLayout.AreEquivalent(x, layout)) is { } existing)
            return existing;

        AvailableLayouts = SortLayouts(AvailableLayouts.Append(layout));
        return layout;
    }

    private static List<TileLayout> SortLayouts(IEnumerable<TileLayout> layouts) =>
        layouts.OrderBy(x => x.TilesPerPattern).ThenBy(x => x.Name).ToList();

    partial void OnSelectedLayoutChanged(TileLayout? value)
    {
        if (value is null || WorkingArranger is not SequentialArranger seqArr || ReferenceEquals(seqArr.TileLayout, value))
            return;

        ChangeElementLayout(value);
    }

    [RelayCommand]
    public async Task CreateCustomLayout()
    {
        if (await _interactions.RequestAsync(new CustomElementLayoutViewModel()) is not { } layout)
            return;

        SelectedLayout = FindOrAddLayout(layout);
    }

    private void ChangeElementLayout(TileLayout layout)
    {
        var seqArr = (SequentialArranger)WorkingArranger;
        seqArr.ChangeElementLayout(layout);
        ArrangerWidthIncrement = layout.Width;
        ArrangerHeightIncrement = layout.Height;
        _tiledArrangerWidth = WorkingArranger.ArrangerElementSize.Width;
        _tiledArrangerHeight = WorkingArranger.ArrangerElementSize.Height;

        OnPropertyChanged(nameof(TiledArrangerWidth));
        OnPropertyChanged(nameof(TiledArrangerHeight));

        CreateImages();
        ArrangerPageSize = (int)seqArr.ArrangerBitSize / 8;
        MaxFileDecodingOffset = seqArr.FileSize - ArrangerPageSize;
    }

    private void ChangeCodec()
    {
        var codec = _codecService.CodecFactory.CreateCodec(SelectedCodecName, default);
        Guard.IsNotNull(codec);

        if (codec.Layout == ImageMagitek.Codec.ImageLayout.Tiled)
        {
            _tiledElementHeight = codec.Height;
            _tiledElementWidth = codec.Width;

            ((SequentialArranger)WorkingArranger).ChangeCodec(codec, TiledArrangerWidth, TiledArrangerHeight);
            SnapMode = SnapMode.Element;

            OnPropertyChanged(nameof(TiledElementWidth));
            OnPropertyChanged(nameof(TiledElementHeight));
        }
        else if (codec.Layout == ImageMagitek.Codec.ImageLayout.Single)
        {
            GridSettings.ShowGridlines = false;
            _linearArrangerHeight = codec.Height;
            _linearArrangerWidth = codec.Width;

            ((SequentialArranger)WorkingArranger).ChangeCodec(codec, 1, 1);
            SnapMode = SnapMode.Pixel;

            OnPropertyChanged(nameof(LinearArrangerWidth));
            OnPropertyChanged(nameof(LinearArrangerHeight));
        }

        _fileOffset = ((SequentialArranger)WorkingArranger).Address.ByteOffset;
        ArrangerPageSize = (int)((SequentialArranger)WorkingArranger).ArrangerBitSize / 8;
        MaxFileDecodingOffset = ((SequentialArranger)WorkingArranger).FileSize - ArrangerPageSize;
        CanCodecResize = codec.CanResize;
        ElementWidthIncrement = codec.WidthResizeIncrement;
        ElementHeightIncrement = codec.HeightResizeIncrement;
        CreateImages();
        NotifyColorTypeChanged();
        GridSettings.ResetSpacing(WorkingArranger);

        OnPropertyChanged(nameof(FileOffset));
        OnPropertyChanged(nameof(IsTiledLayout));
        OnPropertyChanged(nameof(IsSingleLayout));
    }

    private void ChangePalette(PaletteModel pal)
    {
        ((SequentialArranger)WorkingArranger).ChangePalette(pal.Palette);
        InvalidateEditor(InvalidationLevel.Display);
    }

    private bool ChangeCodecDimensions(int width, int height)
    {
        var codec = _codecService.CodecFactory.CreateCodec(SelectedCodecName, new Size(width, height));

        if (codec is null)
            return false;

        ((SequentialArranger)WorkingArranger).ChangeCodec(codec);
        CreateImages();

        // A tiled codec's dimensions are the element size, so the grid follows it; for single layouts they are the image size
        if (IsTiledLayout)
            GridSettings.ResetSpacing(WorkingArranger);

        return true;
    }
}