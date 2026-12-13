using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;

public class DialogueManager : Singleton<DialogueManager>
{
    private const string DISH_TOKEN = "[DISH]";
    private const string DISH_REQUEST = "I'll have a [DISH].";

    [SerializeField] private DialoguePlayer _dialoguePlayer;
    [SerializeField] private DialogueRegistry _dialogueFiles;

    public void PlayDialogue(List<string> dialogue, CustomerData data, Action callback)
    {
        _dialoguePlayer.PlayDialogue(InsertDishName(dialogue, data), callback);
    }

    public CustomerDialogue LoadCustomerDialogue(string filePath)
    {
        TextAsset dialogueFile = Resources.Load<TextAsset>(filePath);
        return LoadCustomerDialogue(dialogueFile);
    }

    public CustomerDialogue LoadCustomerDialogue(TextAsset dialogueFile)
    {
        CustomerDialogue dialogue = JsonUtility.FromJson<CustomerDialogue>(dialogueFile.text);
        InsertDishRequest(dialogue);
        return dialogue;
    }

    public CustomerDialogue SelectGeneralDialogue(CustomerData data)
    {
        int day = 0;
        StoryRoute route = StoryRoute.ANY;
        AppearanceTime appearance = AppearanceTime.UNSPECIFIED;

        if (SaveManager.Instance?.Player != null)
        {
            day = SaveManager.Instance.Player.Day; 
            route = SaveManager.Instance.Player.resistanceScore > 7.0f ? StoryRoute.RESISTANCE : StoryRoute.WARLORD;
        }

        if (day <= 10) appearance = AppearanceTime.EARLY;
        else if (day <= 20) appearance = AppearanceTime.MIDDLE;
        else appearance = AppearanceTime.LATE;

        List<DialogueEntry> entries = _dialogueFiles.DialogueEntries.FindAll(entry => 
            (entry.Route == route || entry.Route == StoryRoute.ANY) &&
            (entry.Appearence == appearance || entry.Appearence == AppearanceTime.UNSPECIFIED) &&
            entry.Spoilage == data.spoilage
        );

        if (entries.Count == 0)
        {
            Debug.LogError($"No matching dialogue entries could be found for Spoilage: {data.spoilage}, Day {day}, Route: {route}, Appearance: {appearance}");
            return null;
        }

        DialogueEntry entry = entries[UnityEngine.Random.Range(0, entries.Count)];
        return LoadCustomerDialogue(entry.DialogueFile);
    }

    public bool ExpectsDish(CustomerDialogue dialogue)
    {
        return dialogue != null && (HasAnyLine(dialogue.Success) || HasAnyLine(dialogue.Fail));
    }

    private void InsertDishRequest(CustomerDialogue dialogue)
    {
        if (dialogue == null || dialogue.Intro == null) return;
        if (!ExpectsDish(dialogue)) return;
        if (dialogue.Intro.Any(line => line != null && line.Contains(DISH_TOKEN))) return;

        dialogue.Intro.Add(DISH_REQUEST);
    }

    private static bool HasAnyLine(List<string> lines)
    {
        return lines != null && lines.Any(line => !string.IsNullOrWhiteSpace(line));
    }

    private List<string> InsertDishName(List<string> lines, CustomerData data)
    {
        if (data.orders.Count == 0) return lines.Where(line => line != DISH_REQUEST).ToList();

        return lines.Select(
            line => Regex.Replace(line, @"\[DISH\]", data.orders[0].name)
        ).ToList();
    }
}
