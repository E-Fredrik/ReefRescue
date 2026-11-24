using NUnit.Framework;
using ReefRescue.Story;

namespace ReefRescue.Tests
{
    public class StoryTests
    {
        [Test]
        public void TyperRevealsCharactersOverTime()
        {
            var typer = new DialogueTyper(10f);
            typer.Begin("Hello reef");
            typer.Tick(0.35f);
            Assert.AreEqual("Hel", typer.VisibleText);
            Assert.IsFalse(typer.IsComplete);
        }

        [Test]
        public void TyperNeverShowsMoreThanTheLine()
        {
            var typer = new DialogueTyper(10f);
            typer.Begin("Hi");
            typer.Tick(5f);
            Assert.AreEqual("Hi", typer.VisibleText);
            Assert.IsTrue(typer.IsComplete);
        }

        [Test]
        public void FinishShowsTheWholeLineAtOnce()
        {
            var typer = new DialogueTyper(10f);
            typer.Begin("You'll earn it down there.");
            typer.Finish();
            Assert.AreEqual("You'll earn it down there.", typer.VisibleText);
        }

        [Test]
        public void BeginRestartsFromNothing()
        {
            var typer = new DialogueTyper(10f);
            typer.Begin("First line");
            typer.Finish();
            typer.Begin("Second");
            Assert.AreEqual(string.Empty, typer.VisibleText);
        }

        [Test]
        public void EmptyOrMissingTextIsCompleteRightAway()
        {
            var typer = new DialogueTyper(10f);
            typer.Begin(null);
            Assert.IsTrue(typer.IsComplete);
            Assert.AreEqual(string.Empty, typer.VisibleText);
        }

        [Test]
        public void NegativeTimeDoesNotRewind()
        {
            var typer = new DialogueTyper(10f);
            typer.Begin("Hello");
            typer.Tick(0.2f);
            typer.Tick(-1f);
            Assert.AreEqual("He", typer.VisibleText);
        }
    }
}
