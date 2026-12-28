using System.IO;
using NUnit.Framework;
using ProjectTroll.Save;
using UnityEngine;

/// <summary>Save file safety: round trip, backups, corruption recovery and validation.</summary>
public class SaveSystemTests
{
    private string dir;

    [SetUp]
    public void SetUp()
    {
        dir = Path.Combine(Application.temporaryCachePath, "pt_save_tests");
        if (Directory.Exists(dir)) Directory.Delete(dir, true);
        SaveSystem.FilePath = Path.Combine(dir, "save.json");
    }

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(dir)) Directory.Delete(dir, true);
        SaveSystem.FilePath = null;
    }

    private static SaveData Sample()
    {
        var d = new SaveData();
        var r = d.GetOrAdd("W1-L01");
        r.completed = true; r.completions = 2; r.deaths = 7; r.bestTime = 11.5f; r.fewestDeaths = 1;
        d.totalDeaths = 7;
        d.settings.musicVolume = 0.3f;
        return d;
    }

    [Test]
    public void MissingFileGivesFreshSave()
    {
        var d = SaveSystem.Load();
        Assert.AreEqual(SaveSystem.Source.Fresh, SaveSystem.LastLoadSource);
        Assert.AreEqual(SaveData.CurrentVersion, d.version);
        Assert.AreEqual(0, d.levels.Count);
    }

    [Test]
    public void SaveThenLoadRoundTrips()
    {
        SaveSystem.Save(Sample());
        var d = SaveSystem.Load();
        Assert.AreEqual(SaveSystem.Source.Main, SaveSystem.LastLoadSource);
        var r = d.Find("W1-L01");
        Assert.IsTrue(r.completed);
        Assert.AreEqual(2, r.completions);
        Assert.AreEqual(7, r.deaths);
        Assert.AreEqual(11.5f, r.bestTime, 1e-4f);
        Assert.AreEqual(1, r.fewestDeaths);
        Assert.AreEqual(0.3f, d.settings.musicVolume, 1e-4f);
        Assert.IsFalse(File.Exists(SaveSystem.FilePath + ".tmp"), "Temp file should be gone after saving.");
    }

    [Test]
    public void SavingKeepsThePreviousSaveAsBackup()
    {
        SaveSystem.Save(Sample());
        var d = Sample();
        d.GetOrAdd("W1-L02").completed = true;
        SaveSystem.Save(d);
        Assert.IsTrue(File.Exists(SaveSystem.BackupPath));
        StringAssert.DoesNotContain("W1-L02", File.ReadAllText(SaveSystem.BackupPath));
        StringAssert.Contains("W1-L02", File.ReadAllText(SaveSystem.FilePath));
    }

    [Test]
    public void DamagedSaveFallsBackToBackup()
    {
        SaveSystem.Save(Sample());
        SaveSystem.Save(Sample());                       // creates the backup
        File.WriteAllText(SaveSystem.FilePath, "{ \"version\": 1, \"levels\": [ {\"levelId\": ");  // truncated write
        var d = SaveSystem.Load();
        Assert.AreEqual(SaveSystem.Source.Backup, SaveSystem.LastLoadSource);
        Assert.IsTrue(d.IsCompleted("W1-L01"));
    }

    [Test]
    public void SaveAndBackupBothDamagedStartsFreshWithoutThrowing()
    {
        Directory.CreateDirectory(dir);
        File.WriteAllText(SaveSystem.FilePath, "not json at all");
        File.WriteAllBytes(SaveSystem.BackupPath, new byte[] { 0, 255, 3, 7 });
        var d = SaveSystem.Load();
        Assert.AreEqual(SaveSystem.Source.Fresh, SaveSystem.LastLoadSource);
        Assert.AreEqual(0, d.levels.Count);
        SaveSystem.Save(d); // and the game can save over it
        Assert.AreEqual(SaveSystem.Source.Main, (SaveSystem.Load() != null ? SaveSystem.LastLoadSource : SaveSystem.Source.Fresh));
    }

    [Test]
    public void DamagedSavesAreKeptBeforeAnythingOverwritesThem()
    {
        UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
        Directory.CreateDirectory(dir);
        File.WriteAllText(SaveSystem.FilePath, "{ \"levels\": [ { \"levelId\": \"W1-");
        File.WriteAllText(SaveSystem.BackupPath, "not json");
        SaveSystem.Load();
        SaveSystem.Save(new SaveData());
        var copies = Directory.GetFiles(dir, "save.json*.damaged-*");
        Assert.AreEqual(2, copies.Length, "Both damaged files are copied aside.");
        Assert.IsTrue(System.Array.Exists(copies, c => File.ReadAllText(c).Contains("W1-")), "The damaged main file's text is preserved.");
    }

    [Test]
    public void AFailedSaveIsReportedNotThrown()
    {
        UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, "blocker"), "a file where a folder should be");
        SaveSystem.FilePath = Path.Combine(dir, "blocker", "save.json");
        ProjectTroll.Progression.GameProgress.Reload();
        Assert.DoesNotThrow(() => ProjectTroll.Progression.GameProgress.Save());
        Assert.IsNotNull(ProjectTroll.Progression.GameProgress.SaveError, "The UI can tell the player.");
        SaveSystem.FilePath = Path.Combine(dir, "save.json");
        ProjectTroll.Progression.GameProgress.Reload();
        ProjectTroll.Progression.GameProgress.Save();
        Assert.IsNull(ProjectTroll.Progression.GameProgress.SaveError, "Cleared once saving works again.");
        ProjectTroll.Progression.GameProgress.Reload();
    }

    [Test]
    public void ImpossibleValuesAreRepairedOnLoad()
    {
        Directory.CreateDirectory(dir);
        File.WriteAllText(SaveSystem.FilePath, @"{
            ""version"": 1, ""totalDeaths"": -5,
            ""levels"": [
              {""levelId"": ""W1-L01"", ""completed"": true, ""completions"": 0, ""deaths"": -3, ""bestTime"": -2, ""fewestDeaths"": -9},
              {""levelId"": ""W1-L01"", ""completed"": false, ""completions"": 1, ""deaths"": 4, ""bestTime"": 9.5, ""fewestDeaths"": 2},
              {""levelId"": """", ""completed"": true}
            ],
            ""settings"": {""masterVolume"": 7, ""musicVolume"": -1, ""sfxVolume"": 0.5}
        }");
        var d = SaveSystem.Load();
        Assert.AreEqual(1, d.levels.Count, "Duplicates merged and empty IDs dropped.");
        var r = d.levels[0];
        Assert.IsTrue(r.completed);
        Assert.AreEqual(2, r.completions);
        Assert.AreEqual(4, r.deaths);
        Assert.AreEqual(9.5f, r.bestTime, 1e-4f);
        Assert.AreEqual(2, r.fewestDeaths);
        Assert.AreEqual(0, d.totalDeaths);
        Assert.AreEqual(1f, d.settings.masterVolume);
        Assert.AreEqual(0f, d.settings.musicVolume);
    }

    [Test]
    public void SaveFromANewerGameVersionStillLoads()
    {
        Directory.CreateDirectory(dir);
        File.WriteAllText(SaveSystem.FilePath, @"{""version"": 9, ""futureField"": 3, ""levels"": [{""levelId"": ""W2-L13"", ""completed"": true}]}");
        var d = SaveSystem.Load();
        Assert.AreEqual(SaveSystem.Source.Main, SaveSystem.LastLoadSource);
        Assert.IsTrue(d.IsCompleted("W2-L13"));
    }
}
