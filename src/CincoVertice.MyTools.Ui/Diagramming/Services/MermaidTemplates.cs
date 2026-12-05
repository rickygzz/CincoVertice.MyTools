using CincoVertice.MyTools.Ui.Diagramming.Models;

namespace CincoVertice.MyTools.Ui.Diagramming.Services;

/// <summary>
///     The Mermaid window's Templates menu, in its order: flowcharts to start from, each using only what
///     <see cref="MermaidParser"/> reads (a test draws every one), so a new one needs only its entry here.
/// </summary>
public static class MermaidTemplates
{
    // \n, as the Mermaid object keeps its text, whatever line endings this file was checked out with
    public static IReadOnlyList<MermaidTemplateModel> All { get; } =
    [
        .. Templates().Select(template => template with { Text = template.Text.ReplaceLineEndings("\n") }),
    ];

    private static IEnumerable<MermaidTemplateModel> Templates() =>
    [
        new(
            "Steps in order",
            "A start, a few steps one after another, and an end, left to right",
            """
            flowchart LR
                Start([Start]) --> Plan[Plan the trip]
                Plan --> Book[Book the hotel]
                Book --> Pack[Pack]
                Pack --> Go([Go])
            """),
        new(
            "Yes or no",
            "A question with two ways on, which meet again",
            """
            flowchart TD
                Start([Start]) --> Rain{Is it raining?}
                Rain -->|Yes| Museum[Visit the museum]
                Rain -->|No| Hike[Go hiking]
                Museum --> Done([Done])
                Hike --> Done
            """),
        new(
            "Repeat until done",
            "A step done again until a check passes: a link back up",
            """
            flowchart TD
                Draft[Write a draft] --> Review{Approved?}
                Review -->|No| Changes[Make changes]
                Changes --> Review
                Review -->|Yes| Publish([Publish])
            """),
        new(
            "Approval",
            "A request two people approve in turn; either one can reject it",
            """
            flowchart LR
                Request([Request]) --> Manager{Manager approves?}
                Manager -->|Yes| Finance{Finance approves?}
                Manager -->|No| Rejected([Rejected])
                Finance -->|Yes| Approved([Approved])
                Finance -->|No| Rejected
            """),
        new(
            "Troubleshooting",
            "Questions one after another, each with what to do",
            """
            flowchart TD
                Problem[The printer doesn't print] --> Power{Is it on?}
                Power -->|No| TurnOn[Turn it on]
                Power -->|Yes| Paper{Does it have paper?}
                Paper -->|No| AddPaper[Add paper]
                Paper -->|Yes| Restart[Restart the printer and the computer]
            """),
        new(
            "Sign in",
            "A screen, input, a check and an error that goes back to the input",
            """
            flowchart TD
                Open([Open the app]) --> Signed{Signed in?}
                Signed -->|Yes| Home[Home page]
                Signed -->|No| Form[/Enter name and password/]
                Form --> Valid{Valid?}
                Valid -->|Yes| Home
                Valid -->|No| Error[Show what's wrong]
                Error --> Form
            """),
        new(
            "Build and release",
            "A pipeline: build, test, and deploy, back to the start when tests fail",
            """
            flowchart LR
                Commit([Commit]) --> Build[Build]
                Build --> Tests{Tests pass?}
                Tests -->|No| Fix[Fix it]
                Fix --> Commit
                Tests -->|Yes| Staging[Deploy to staging]
                Staging ==> Production[Deploy to production]
            """),
        new(
            "Web app",
            "Parts of a system in groups (subgraphs), with a database and a dotted link",
            """
            flowchart LR
                User((User)) --> Site
                subgraph Front [Front end]
                    Site[Web site]
                end
                subgraph Back [Back end]
                    Api[API]
                    Jobs[Background jobs]
                end
                Site --> Api
                Api --> Db[(Database)]
                Jobs --> Db
                Api -.->|queues| Jobs
            """),
        new(
            "Several into one",
            "Many sources joined into one result, written on one line with &",
            """
            flowchart LR
                Sales[Sales] & Web[Web visits] & Support[Support tickets] --> Combine[Combine]
                Combine --> Report[[Weekly report]]
                Report --> Meeting([Team meeting])
            """),
        new(
            "Hierarchy",
            "A tree from the top down, as an organization chart",
            """
            flowchart TD
                Director[Director] --> Operations[Operations]
                Director --> Development[Development]
                Director --> Sales[Sales]
                Development --> WebTeam[Web team]
                Development --> AppsTeam[Apps team]
            """),
    ];
}
