using VizArchitect.App.Desktop.Dialogs;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.Fakes;

/// <summary>
/// A dialog service whose answers are queued by the test, in the order they'll be asked for.
/// Asking for an answer that wasn't queued fails the test.
/// </summary>
public sealed class ScriptedDialogService : IDialogService
{
  private readonly Queue<string?> foldersToSave = new Queue<string?>();
  private readonly Queue<string?> systemFilesToOpen = new Queue<string?>();
  private readonly Queue<string?> systemOrPlanFilesToOpen = new Queue<string?>();
  private readonly Queue<string?> planFilesToSave = new Queue<string?>();
  private readonly List<PlanFilePick> planFilePicks = new List<PlanFilePick>();
  private readonly Queue<string?> planFilesToOpen = new Queue<string?>();
  private readonly List<string?> planFileOpenStartFolders = new List<string?>();
  private readonly Queue<string?> codeFolders = new Queue<string?>();
  private readonly Queue<string?> buildUnitFiles = new Queue<string?>();
  private readonly Queue<string?> buildUnitFolders = new Queue<string?>();
  private readonly List<string?> buildUnitPickerStartFolders = new List<string?>();
  private readonly Queue<string?> codeArtifactsFolders = new Queue<string?>();
  private readonly List<string?> codeArtifactsFolderPickerStartFolders = new List<string?>();
  private readonly Queue<UnsavedChoice> unsavedChoices = new Queue<UnsavedChoice>();
  private readonly Queue<CodeArtifactsCarryOver?> carryOvers = new Queue<CodeArtifactsCarryOver?>();
  private readonly List<CodeArtifactsCarryOverQuestion> carryOversAsked = new List<CodeArtifactsCarryOverQuestion>();
  private readonly List<bool> unsavedDiscardOffers = new List<bool>();
  private readonly Queue<Func<object, Task<bool>>> dialogAnswers = new Queue<Func<object, Task<bool>>>();
  private readonly Queue<bool> confirmAnswers = new Queue<bool>();
  private readonly Queue<string?> comments = new Queue<string?>();
  private readonly List<string> errorsShown = new List<string>();
  private readonly List<ShownInfo> infoShown = new List<ShownInfo>();
  private readonly List<string> confirmQuestionsAsked = new List<string>();

  /// <summary>
  /// Every error message shown, in order.
  /// </summary>
  public IReadOnlyList<string> ErrorsShown => errorsShown;

  /// <summary>
  /// Every message shown that wasn't an error, with its title, in order.
  /// </summary>
  public IReadOnlyList<ShownInfo> InfoShown => infoShown;

  /// <summary>
  /// Every confirmation question asked, in order.
  /// </summary>
  public IReadOnlyList<string> ConfirmQuestionsAsked => confirmQuestionsAsked;

  /// <summary>
  /// The folder each build unit file or folder picker started in, in order.
  /// </summary>
  public IReadOnlyList<string?> BuildUnitPickerStartFolders => buildUnitPickerStartFolders;

  /// <summary>
  /// Every "what happens to the code artifacts" question asked, in order.
  /// </summary>
  public IReadOnlyList<CodeArtifactsCarryOverQuestion> CodeArtifactsCarryOversAsked => carryOversAsked;

  /// <summary>
  /// The folder each code artifacts folder picker started in, in order.
  /// </summary>
  public IReadOnlyList<string?> CodeArtifactsFolderPickerStartFolders => codeArtifactsFolderPickerStartFolders;

  /// <summary>
  /// What each "where to save the plan file" picker suggested, in order.
  /// </summary>
  public IReadOnlyList<PlanFilePick> PlanFilePicks => planFilePicks;

  /// <summary>
  /// The folder each "which plan file to open" question started in, in order.
  /// </summary>
  public IReadOnlyList<string?> PlanFileOpenStartFolders => planFileOpenStartFolders;

  /// <summary>
  /// How many times the user was asked about unsaved work.
  /// </summary>
  public int UnsavedQuestionsAsked { get; private set; }

  /// <summary>
  /// For each "save your work" question, in order, whether it offered Discard.
  /// </summary>
  public IReadOnlyList<bool> UnsavedDiscardOffers => unsavedDiscardOffers;

  /// <summary>
  /// Queues the answer to the next "where does the folder go" question. Null backs out.
  /// </summary>
  public void AnswerFolderToSave(string? folderPath) => foldersToSave.Enqueue(folderPath);

  /// <summary>
  /// Queues the answer to the next "which system file to open" question. Null backs out.
  /// </summary>
  public void AnswerSystemFileToOpen(string? systemFilePath) => systemFilesToOpen.Enqueue(systemFilePath);

  /// <summary>
  /// Queues the answer to the next File → Open… question: a system file, a plan file, or any other
  /// file. Null backs out.
  /// </summary>
  public void AnswerSystemOrPlanFileToOpen(string? filePath) => systemOrPlanFilesToOpen.Enqueue(filePath);

  /// <summary>
  /// Queues the answer to the next "where to save the plan file" question. Null backs out.
  /// </summary>
  public void AnswerPlanFileToSave(string? planFilePath) => planFilesToSave.Enqueue(planFilePath);

  /// <summary>
  /// Queues the answer to the next "which plan file to open" question. Null backs out.
  /// </summary>
  public void AnswerPlanFileToOpen(string? planFilePath) => planFilesToOpen.Enqueue(planFilePath);

  /// <summary>
  /// Queues the answer to the next "where is the code" question. Null backs out.
  /// </summary>
  public void AnswerCodeFolder(string? folderPath) => codeFolders.Enqueue(folderPath);

  /// <summary>
  /// Queues the answer to the next "which file is the build unit's code in" question. Null backs
  /// out.
  /// </summary>
  public void AnswerBuildUnitFile(string? filePath) => buildUnitFiles.Enqueue(filePath);

  /// <summary>
  /// Queues the answer to the next "which folder is the build unit's code in" question. Null backs
  /// out.
  /// </summary>
  public void AnswerBuildUnitFolder(string? folderPath) => buildUnitFolders.Enqueue(folderPath);

  /// <summary>
  /// Queues the answer to the next "which folder for code artifacts" question. Null backs out.
  /// </summary>
  public void AnswerCodeArtifactsFolder(string? folderPath) => codeArtifactsFolders.Enqueue(folderPath);

  /// <summary>
  /// Queues the answer to the next unsaved-work question.
  /// </summary>
  public void AnswerUnsaved(UnsavedChoice choice) => unsavedChoices.Enqueue(choice);

  /// <summary>
  /// Queues the answer to the next "what happens to the code artifacts" question. Null cancels.
  /// </summary>
  public void AnswerCodeArtifactsCarryOver(CodeArtifactsCarryOver? carryOver) => carryOvers.Enqueue(carryOver);

  /// <summary>
  /// Queues the answer to the next confirmation: true confirms, false cancels.
  /// </summary>
  public void AnswerConfirm(bool isConfirmed) => confirmAnswers.Enqueue(isConfirmed);

  /// <summary>
  /// Queues the answer to the next Comment dialog: the text typed, or null to back out.
  /// </summary>
  public void AnswerComment(string? text) => comments.Enqueue(text);

  /// <summary>
  /// Queues the next dialog's answer. The function gets the dialog's view model, can fill it in
  /// as the user would, and returns true to confirm or false to cancel.
  /// </summary>
  public void AnswerDialog(Func<object, bool> answer) => dialogAnswers.Enqueue(dialog => Task.FromResult(answer(dialog)));

  /// <summary>
  /// Queues the answer to the next dialog shown, for a dialog whose OK runs in the background:
  /// the dialog's own confirm, awaited.
  /// </summary>
  public void AnswerDialog(Func<object, Task<bool>> answer) => dialogAnswers.Enqueue(answer);

  /// <inheritdoc />
  public Task<string?> PickFolderToSave() => Task.FromResult(Next(foldersToSave, "folder to save"));

  /// <inheritdoc />
  public Task<string?> PickSystemFileToOpen() => Task.FromResult(Next(systemFilesToOpen, "system file to open"));

  /// <inheritdoc />
  public Task<string?> PickSystemOrPlanFileToOpen() => Task.FromResult(Next(systemOrPlanFilesToOpen, "system or plan file to open"));

  /// <inheritdoc />
  public Task<string?> PickPlanFileToSave(string suggestedName, string? startFolder)
  {
    planFilePicks.Add(new PlanFilePick(suggestedName, startFolder));
    string? planFilePath = Next(planFilesToSave, "plan file to save");
    return Task.FromResult(planFilePath);
  }

  /// <inheritdoc />
  public Task<string?> PickPlanFileToOpen(string? startFolder)
  {
    planFileOpenStartFolders.Add(startFolder);
    string? planFilePath = Next(planFilesToOpen, "plan file to open");
    return Task.FromResult(planFilePath);
  }

  /// <inheritdoc />
  public Task<string?> PickCodeFolder() => Task.FromResult(Next(codeFolders, "code folder"));

  /// <inheritdoc />
  public Task<string?> PickBuildUnitFile(string? startFolder)
  {
    buildUnitPickerStartFolders.Add(startFolder);
    string? filePath = Next(buildUnitFiles, "build unit file");
    return Task.FromResult(filePath);
  }

  /// <inheritdoc />
  public Task<string?> PickBuildUnitFolder(string? startFolder)
  {
    buildUnitPickerStartFolders.Add(startFolder);
    string? folderPath = Next(buildUnitFolders, "build unit folder");
    return Task.FromResult(folderPath);
  }

  /// <inheritdoc />
  public Task<string?> PickCodeArtifactsFolder(string? startFolder)
  {
    codeArtifactsFolderPickerStartFolders.Add(startFolder);
    string? folderPath = Next(codeArtifactsFolders, "code artifacts folder");
    return Task.FromResult(folderPath);
  }

  /// <inheritdoc />
  public Task<UnsavedChoice> AskUnsaved(bool canDiscard)
  {
    UnsavedQuestionsAsked++;
    unsavedDiscardOffers.Add(canDiscard);
    UnsavedChoice choice = Next(unsavedChoices, "unsaved choice");
    return Task.FromResult(choice);
  }

  /// <inheritdoc />
  public Task<CodeArtifactsCarryOver?> AskCodeArtifactsCarryOver(CodeArtifactsCarryOverQuestion question)
  {
    carryOversAsked.Add(question);
    CodeArtifactsCarryOver? carryOver = Next(carryOvers, "code artifacts carry-over");
    return Task.FromResult(carryOver);
  }

  /// <inheritdoc />
  public Task<bool> Confirm(string title, string question, string confirmText)
  {
    confirmQuestionsAsked.Add(question);
    bool isConfirmed = Next(confirmAnswers, "confirmation answer");
    return Task.FromResult(isConfirmed);
  }

  /// <inheritdoc />
  public Task ShowError(string message)
  {
    errorsShown.Add(message);
    return Task.CompletedTask;
  }

  /// <inheritdoc />
  public Task ShowInfo(string title, string message)
  {
    infoShown.Add(new ShownInfo(title, message));
    return Task.CompletedTask;
  }

  /// <inheritdoc />
  public Task<string?> AskComment() => Task.FromResult(Next(comments, "comment"));

  /// <inheritdoc />
  public Task<bool> ShowDialog(object dialogViewModel)
  {
    Func<object, Task<bool>> answer = Next(dialogAnswers, "dialog answer");
    return answer(dialogViewModel);
  }

  private static T Next<T>(Queue<T> answers, string whatWasAsked)
  {
    if (answers.Count == 0)
    {
      throw new InvalidOperationException($"The test didn't queue a {whatWasAsked}.");
    }

    return answers.Dequeue();
  }

  /// <summary>
  /// What a "where to save the plan file" picker suggested.
  /// </summary>
  public sealed record PlanFilePick(string SuggestedName, string? StartFolder);
}
