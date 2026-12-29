using NUnit.Framework;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Oil.Tests.EditMode
{
    /// <summary>Confirms the packages the plan depends on work in this Unity version.</summary>
    public class PackageTests
    {
        [Test]
        public void Rendering_UsesUrp() =>
            Assert.IsInstanceOf<UniversalRenderPipelineAsset>(GraphicsSettings.currentRenderPipeline);

        [Test]
        public void Ink_CompilesAndRunsAStoryWithAChoice()
        {
            var story = new Ink.Compiler("Hello.\n* [Sign] Signed.\n* [Leave] Left.\n- -> END\n").Compile();
            Assert.AreEqual("Hello.", story.ContinueMaximally().Trim());
            Assert.AreEqual(2, story.currentChoices.Count);
            story.ChooseChoiceIndex(0);
            Assert.AreEqual("Signed.", story.ContinueMaximally().Trim());
        }

        [Test]
        public void Input_ActionsSupportKeyboardAndGamepad()
        {
            var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/_Project/Data/Controls.inputactions");
            foreach (string name in new[] { "Move", "Interact", "Run", "Back", "Cursor", "Next Week", "Promises", "Underground", "Pause" })
            {
                InputAction action = asset.FindAction("Player/" + name, true);
                Assert.IsTrue(HasGroup(action, "Keyboard&Mouse"), name + " needs a keyboard/mouse binding");
                Assert.IsTrue(HasGroup(action, "Gamepad"), name + " needs a gamepad binding");
            }
        }

        private static bool HasGroup(InputAction action, string group)
        {
            foreach (InputBinding binding in action.bindings)
                if (binding.groups != null && binding.groups.Contains(group)) return true;
            return false;
        }
    }
}
