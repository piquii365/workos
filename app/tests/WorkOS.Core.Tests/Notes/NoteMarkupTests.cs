using WorkOS.Core.Notes.Logic;

namespace WorkOS.Core.Tests.Notes;

public class NoteMarkupTests
{
    [Fact]
    public void Parses_each_marker()
    {
        var items = NoteMarkup.Parse("""
            Intro line, ignored
            [] send the deck
            [ ] book the room
            ? who owns the budget
            ! we ship on Friday
            @tendai will send figures
            """).ToList();

        items.Select(i => (i.Kind, i.Text)).Should().Equal(
            (NoteItemKind.Action, "send the deck"),
            (NoteItemKind.Action, "book the room"),
            (NoteItemKind.Question, "who owns the budget"),
            (NoteItemKind.Decision, "we ship on Friday"),
            (NoteItemKind.Promise, "@tendai will send figures"));
        items[^1].Person.Should().Be("tendai");
    }

    [Fact]
    public void A_marked_line_keeps_its_mention_as_the_person()
    {
        var item = NoteMarkup.Parse("[] @rudo to review").Single();
        item.Kind.Should().Be(NoteItemKind.Action);
        item.Person.Should().Be("rudo");
    }

    [Fact]
    public void An_email_address_is_not_a_mention() =>
        NoteMarkup.Parse("write to me@example.com about it").Should().BeEmpty();

    [Fact]
    public void Empty_markers_and_windows_line_endings_are_handled() =>
        NoteMarkup.Parse("[] \r\n? real question\r\n").Single().Text.Should().Be("real question");

    [Fact]
    public void Null_body_gives_nothing() => NoteMarkup.Parse(null).Should().BeEmpty();
}
