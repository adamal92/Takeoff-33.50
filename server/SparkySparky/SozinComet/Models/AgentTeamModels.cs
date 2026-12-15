namespace SozinComet.Models;

public sealed record AgentTeamRequest(
    string RequestId,
    string CallerId,
    string ConversationId,
    string Objective);

public enum AgentTeamStatus
{
    Completed
}

public sealed record AgentContribution(string RoleId, string Response);

public sealed record AgentTeamResult(
    string RequestId,
    string ConversationId,
    AgentTeamStatus Status,
    string FinalResponse,
    IReadOnlyList<AgentContribution> Contributions);

public sealed record AgentRole(string Id, string Instructions, int Rank = 0);

// https://share.google/aimode/VHODysrlfxg2llxGV

// OR-9	Sergeant Major of the Army / Command Sergeant Major / Sergeant Major (E-9)	רב-סמל מתקדם (Rav Samal Mitkadem)	Sergeant Major
// OR-8	First Sergeant / Master Sergeant (E-8)	רב-סמל ראשון (Rav Samal Rishon)	Master Sergeant
// OR-7	Sergeant First Class (E-7)	רב-סמל (Rav Samal)	Sergeant First Class
// OR-6	Staff Sergeant (E-6)	סמל ראשון (Samal Rishon)	Staff Sergeant
// OR-5	Sergeant (E-5)	סמל (Samal)	Sergeant
// OR-4	Corporal / Specialist (E-4)	רב-טוראי (Rav Turai)	Corporal
// OR-3	Private First Class (E-3)	—	—
// OR-2	Private (E-2)	טוראי (Turai)	Private
// OR-1	Private (E-1)	טוראי (Turai) (Recruit / Tiron)	Private

// Chief Warrant Officer 5 (CW5)	רב-נגד (Rav Nagad)	Chief Warrant Officer
// Chief Warrant Officer 4 (CW4)	רב-נגד משנה (Rav Nagad Mishneh)	Master Warrant Officer
// Chief Warrant Officer 3 (CW3)	רב-סמל בכיר (Rav Samal Bakhir)	Warrant Officer
// Chief Warrant Officer 2 (CW2)	—	—
// Warrant Officer 1 (WO1)	—	—

// OF-10	General of the Army (Wartime only)	—	—
// OF-9	General (O-10)	— (See note on Rav Aluf)	—
// OF-8	Lieutenant General (O-9)	רב-אלוף (Rav Aluf)	Lieutenant General
// OF-7	Major General (O-8)	אלוף (Aluf)	Major General
// OF-6	Brigadier General (O-7)	תת-אלוף (Tat Aluf)	Brigadier General
// OF-5	Colonel (O-6)	אלוף-משנה (Aluf Mishneh)	Colonel
// OF-4	Lieutenant Colonel (O-5)	סגן-אלוף (Sgan Aluf)	Lieutenant Colonel
// OF-3	Major (O-4)	רב-סרן (Rav Seren)	Major
// OF-2	Captain (O-3)	סרן (Seren)	Captain
// OF-1	First Lieutenant (O-2)	סגן (Segen)	Lieutenant
// OF-1	Second Lieutenant (O-1)	סגן-משנה (Segen Mishneh)	Second Lieutenant

public enum AgentRoleRank
{
    Recruit = -1, // OR-1 (E-1) טירון/מלש"ב (Tiron) / Recruit
    Private = 0, // OR-2 (E-2) טוראי
    Corporal = 1, // OR-4 (E-4) רב-טוראי/רב"ט (Rav Turai)
    Sergeant = 2, // OR-5 (E-5) סמל (Samal)
    StaffSergeant = 3, // OR-6 (E-6) סמל ראשון/סמ"ר (Samal Rishon)
    SFC = 4, // OR-7 (E-7) רב-סמל/רס"ל (Rav Samal) / Sergeant First Class
    MasterSergeant = 5, // OR-8 (E-8) רב-סמל ראשון/רס"ר (Rav Samal Rishon) / Master Sergeant
    SergeantMajor = 6, // OR-9 (E-9) רב-סמל מתקדם/רס"מ (Rav Samal Mitkadem) / Sergeant Major
    WarrantOfficer1 = 7, // WO1 (Warrant Officer 1)
    WarrantOfficer2 = 8, // CW2 (Chief Warrant Officer 2)
    WarrantOfficer3 = 9, // CW3 (Chief Warrant Officer 3) רב-סמל בכיר/רס"ב (Rav Samal Bakhir)
    WarrantOfficer4 = 10, // CW4 (Chief Warrant Officer 4) רב-נגד משנה (Rav Nagad Mishneh)
    WarrantOfficer5 = 11, // CW5 (Chief Warrant Officer 5) רב-נגד/רנ"ג (Rav Nagad)
    SecondLieutenant = 12, // OF-1 (O-2) סג"ם/סגן משנה (Segen/Segen Mishneh) / Second Lieutenant
    Lieutenant = 13, // OF-1 (O-2) סגן (Segen/Segen Mishneh) / Lieutenant
    Captain = 14, // OF-2 (O-3) סרן (Seren) / Captain
    Major = 15, // OF-3 (O-4) רב-סרן/רס"ן (Rav Seren) / Major
    LieutenantColonel = 16, // OF-4 (O-5) סגן-אלוף/סא"ל (Sgan Aluf) / Lieutenant Colonel
    Colonel = 17, // OF-5 (O-6) אלוף-משנה/אל"מ (Aluf Mishneh) / Colonel
    BrigadierGeneral = 18, // OF-6 (O-7) תת-אלוף/תא"ל (Tat Aluf) / Brigadier General
    MajorGeneral = 19, // OF-7 (O-8) אלוף (Aluf) / Major General
    LieutenantGeneral = 20, // OF-8 (O-9) רב-אלוף/רא"ל (Rav Aluf) / Lieutenant General
    General = 21, // OF-9 (O-10) רב-אלוף (Rav Aluf) / General
    GeneralOfTheArmy = 22, // OF-9 (O-10) / General of the Army (Wartime only)
    Commander = 100 // Custom rank for team commander/US President/Israeli Prime Minister/Israeli Defense Minister (Rosh HaMemshala/Minister of Defense/Trump Commander-in-Chief)
};

public enum AgentRoleType
{
    Planner = 1,
    Reviewer = 2,
    Synthesizer = 3,
    Coordinator = 4
};

public sealed record AgentTeamOptions(
    IReadOnlyList<AgentRole> Roles,
    int MaxRoleCount = 5,
    int MaxObjectiveLength = 4000,
    int MaxRoleOutputLength = 4000,
    int MaxRoleInstructionLength = 2000)
{
    public static AgentTeamOptions CreateDefault()
        => new(
        [
            new AgentRole(
                "planner",
                "Identify the main aspects of the supplied text task and make a concise plan.",
                Rank: 2),
            new AgentRole(
                "reviewer",
                "Review the previous analysis for clarity and consistency using only the supplied text.",
                Rank: 1),
            new AgentRole(
                "synthesizer",
                "Provide a concise final response based only on the supplied task and prior team contributions.",
                Rank: 2)
        ]);
}

public sealed record AgentTurnRequest(
    string RequestId,
    string CallerId,
    string ConversationId,
    string RoleId,
    string Instructions,
    string Prompt,
    int MaxResponseLength,
    IReadOnlyList<AgentToolFunction>? Tools = null);

public sealed record AgentTurnResponse(string Text);

public sealed record AgentToolFunction(
    string Id,
    string Description,
    Func<string, CancellationToken, Task<string>> InvokeAsync);
