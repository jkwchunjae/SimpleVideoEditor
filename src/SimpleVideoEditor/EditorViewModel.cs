using System.Collections.ObjectModel;
using System.Collections.Specialized;
using CommunityToolkit.Maui.Storage;
using CommunityToolkit.Maui.Views;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Maui.Storage;
using SimpleVideoEditor.Core;
using SimpleVideoEditor.Video;

namespace SimpleVideoEditor;

public partial class EditorViewModel : ObservableObject
{
    private readonly IVideoProbeService probeService;
    private readonly IVideoExportService exportService;
    private readonly IFileSaver fileSaver;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SelectedDurationSeconds))]
    [NotifyPropertyChangedFor(nameof(HasSelectedSource))]
    private VideoSource? selectedSource;

    [ObservableProperty]
    private ClipSegment? selectedClip;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StartTimeLabel))]
    private double startSeconds;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EndTimeLabel))]
    private double endSeconds;

    [ObservableProperty]
    private bool isBusy;

    [ObservableProperty]
    private double exportProgress;

    [ObservableProperty]
    private string statusMessage = "비디오를 추가하세요.";

    [ObservableProperty]
    private MediaSource? previewSource;

    public EditorViewModel(IVideoProbeService probeService, IVideoExportService exportService, IFileSaver fileSaver)
    {
        this.probeService = probeService;
        this.exportService = exportService;
        this.fileSaver = fileSaver;

        Clips.CollectionChanged += OnClipsChanged;
    }

    public ObservableCollection<VideoSource> Sources { get; } = [];

    public ObservableCollection<ClipSegment> Clips { get; } = [];

    public double SelectedDurationSeconds => SelectedSource?.Duration.TotalSeconds ?? 0;

    public bool HasSelectedSource => SelectedSource is not null;

    public string StartTimeLabel => FormatTime(TimeSpan.FromSeconds(StartSeconds));

    public string EndTimeLabel => FormatTime(TimeSpan.FromSeconds(EndSeconds));

    public string ClipCountLabel => $"{Clips.Count}개";

    partial void OnSelectedSourceChanged(VideoSource? value)
    {
        PreviewSource = value is null ? null : MediaSource.FromFile(value.FilePath);
        StartSeconds = 0;
        EndSeconds = value?.Duration.TotalSeconds ?? 0;

        OnPropertyChanged(nameof(SelectedDurationSeconds));
        OnPropertyChanged(nameof(HasSelectedSource));
        AddClipCommand.NotifyCanExecuteChanged();
    }

    partial void OnStartSecondsChanged(double value)
    {
        ClampStart();
        OnPropertyChanged(nameof(StartTimeLabel));
        AddClipCommand.NotifyCanExecuteChanged();
    }

    partial void OnEndSecondsChanged(double value)
    {
        ClampEnd();
        OnPropertyChanged(nameof(EndTimeLabel));
        AddClipCommand.NotifyCanExecuteChanged();
    }

    partial void OnIsBusyChanged(bool value)
    {
        AddVideosCommand.NotifyCanExecuteChanged();
        AddClipCommand.NotifyCanExecuteChanged();
        ExportCommand.NotifyCanExecuteChanged();
        RemoveClipCommand.NotifyCanExecuteChanged();
        MoveClipUpCommand.NotifyCanExecuteChanged();
        MoveClipDownCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand(CanExecute = nameof(CanUseEditor))]
    private async Task AddVideosAsync(CancellationToken cancellationToken)
    {
        try
        {
            IsBusy = true;
            StatusMessage = "비디오를 읽는 중...";

            var files = await FilePicker.Default.PickMultipleAsync(new PickOptions
            {
                PickerTitle = "비디오 선택",
                FileTypes = FilePickerFileType.Videos,
            });

            if (files is null)
            {
                StatusMessage = "선택된 비디오가 없습니다.";
                return;
            }

            var added = 0;
            foreach (var file in files)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var localPath = await EnsureLocalFileAsync(file, cancellationToken);
                if (Sources.Any(source => string.Equals(source.FilePath, localPath, StringComparison.OrdinalIgnoreCase)))
                {
                    continue;
                }

                var source = await probeService.ProbeAsync(localPath, cancellationToken);
                Sources.Add(source);
                SelectedSource ??= source;
                added++;
            }

            StatusMessage = added == 0 ? "추가된 새 비디오가 없습니다." : $"{added}개 비디오를 추가했습니다.";
        }
        catch (OperationCanceledException)
        {
            StatusMessage = "작업이 취소되었습니다.";
        }
        catch (Exception exception)
        {
            StatusMessage = exception.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanAddClip))]
    private void AddClip()
    {
        if (SelectedSource is null)
        {
            return;
        }

        var clip = ClipSegment.Create(
            SelectedSource,
            TimeSpan.FromSeconds(StartSeconds),
            TimeSpan.FromSeconds(EndSeconds),
            Clips.Count);

        Clips.Add(clip);
        SelectedClip = clip;
        StatusMessage = "클립을 추가했습니다.";
    }

    [RelayCommand(CanExecute = nameof(CanModifyClips))]
    private void RemoveClip(ClipSegment? clip)
    {
        if (clip is null)
        {
            return;
        }

        Clips.Remove(clip);
        ReorderClips();
        StatusMessage = "클립을 삭제했습니다.";
    }

    [RelayCommand(CanExecute = nameof(CanModifyClips))]
    private void MoveClipUp(ClipSegment? clip)
    {
        MoveClip(clip, -1);
    }

    [RelayCommand(CanExecute = nameof(CanModifyClips))]
    private void MoveClipDown(ClipSegment? clip)
    {
        MoveClip(clip, 1);
    }

    [RelayCommand(CanExecute = nameof(CanExport))]
    private async Task ExportAsync(CancellationToken cancellationToken)
    {
        string? tempOutputPath = null;

        try
        {
            IsBusy = true;
            ExportProgress = 0;
            StatusMessage = "내보내는 중...";

            var exportDirectory = Path.Combine(FileSystem.CacheDirectory, "exports");
            Directory.CreateDirectory(exportDirectory);

            tempOutputPath = Path.Combine(exportDirectory, $"SimpleVideoEditor_{DateTime.Now:yyyyMMdd_HHmmss}.mp4");
            var progress = new Progress<ExportProgress>(update =>
            {
                ExportProgress = update.Value;
                StatusMessage = update.Message;
            });

            var result = await exportService.ExportAsync(Clips.ToArray(), tempOutputPath, progress, cancellationToken);
            await using var stream = File.OpenRead(result.OutputPath);
            var saveResult = await fileSaver.SaveAsync(Path.GetFileName(result.OutputPath), stream, cancellationToken);

            if (!saveResult.IsSuccessful)
            {
                throw saveResult.Exception ?? new InvalidOperationException("파일 저장에 실패했습니다.");
            }

            ExportProgress = 1;
            StatusMessage = string.IsNullOrWhiteSpace(saveResult.FilePath)
                ? "내보내기를 완료했습니다."
                : $"내보내기 완료: {saveResult.FilePath}";
        }
        catch (OperationCanceledException)
        {
            StatusMessage = "내보내기가 취소되었습니다.";
        }
        catch (Exception exception)
        {
            StatusMessage = exception.Message;
        }
        finally
        {
            IsBusy = false;

            if (!string.IsNullOrWhiteSpace(tempOutputPath) && File.Exists(tempOutputPath))
            {
                File.Delete(tempOutputPath);
            }
        }
    }

    private bool CanUseEditor()
    {
        return !IsBusy;
    }

    private bool CanAddClip()
    {
        return !IsBusy && SelectedSource is not null && EndSeconds > StartSeconds;
    }

    private bool CanModifyClips(ClipSegment? clip)
    {
        return !IsBusy && clip is not null;
    }

    private bool CanExport()
    {
        return !IsBusy && Clips.Count > 0;
    }

    private void MoveClip(ClipSegment? clip, int offset)
    {
        if (clip is null)
        {
            return;
        }

        var oldIndex = Clips.IndexOf(clip);
        var newIndex = oldIndex + offset;
        if (oldIndex < 0 || newIndex < 0 || newIndex >= Clips.Count)
        {
            return;
        }

        Clips.Move(oldIndex, newIndex);
        ReorderClips();
        SelectedClip = Clips[newIndex];
    }

    private void ReorderClips()
    {
        for (var index = 0; index < Clips.Count; index++)
        {
            Clips[index] = Clips[index] with { Order = index };
        }
    }

    private void ClampStart()
    {
        if (SelectedSource is null)
        {
            return;
        }

        var maximum = SelectedDurationSeconds;
        var clamped = Math.Clamp(StartSeconds, 0, Math.Max(0, maximum));
        if (!clamped.Equals(StartSeconds))
        {
            StartSeconds = clamped;
            return;
        }

        if (EndSeconds <= StartSeconds && maximum > 0)
        {
            EndSeconds = Math.Min(maximum, StartSeconds + 1);
        }
    }

    private void ClampEnd()
    {
        if (SelectedSource is null)
        {
            return;
        }

        var maximum = SelectedDurationSeconds;
        var clamped = Math.Clamp(EndSeconds, 0, Math.Max(0, maximum));
        if (!clamped.Equals(EndSeconds))
        {
            EndSeconds = clamped;
            return;
        }

        if (EndSeconds <= StartSeconds && maximum > 0)
        {
            StartSeconds = Math.Max(0, EndSeconds - 1);
        }
    }

    private void OnClipsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        OnPropertyChanged(nameof(ClipCountLabel));
        ExportCommand.NotifyCanExecuteChanged();
    }

    private static async Task<string> EnsureLocalFileAsync(FileResult file, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(file.FullPath) && File.Exists(file.FullPath))
        {
            return file.FullPath;
        }

        var importDirectory = Path.Combine(FileSystem.CacheDirectory, "imports");
        Directory.CreateDirectory(importDirectory);

        var safeFileName = string.Join("_", file.FileName.Split(Path.GetInvalidFileNameChars()));
        var localPath = Path.Combine(importDirectory, $"{Guid.NewGuid():N}_{safeFileName}");

        await using var input = await file.OpenReadAsync();
        await using var output = File.Create(localPath);
        await input.CopyToAsync(output, cancellationToken);

        return localPath;
    }

    private static string FormatTime(TimeSpan time)
    {
        return time.ToString(time.TotalHours >= 1 ? @"hh\:mm\:ss" : @"mm\:ss");
    }
}
