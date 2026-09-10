
using GetOut.Core;
using GetOut.Network;
using GetOut.Player;
using NUnit.Framework;
using UnityEngine;

public class PlayerInputMapperTests
{
    [Test]
    public void MoveDirection의_y가_moveZ로_매핑된다()
    {
        PlayerInputData data = new PlayerInputData
        {
            MoveDirection = new Vector2(0.25f, 0.75f)
        };

        MoveIntent intent = PlayerInputMapper.ToMoveIntent(data);

        Assert.AreEqual(0.25f, intent.moveX, 0.0001f);
        Assert.AreEqual(0.75f, intent.moveZ, 0.0001f);
    }

    [Test]
    public void LookDelta의_x와_y가_각각_lookX와_lookY로_매핑된다()
    {
        PlayerInputData data = new PlayerInputData
        {
            LookDelta = new Vector2(12f, -7f)
        };

        LookIntent intent = PlayerInputMapper.ToLookIntent(data);

        Assert.AreEqual(12f, intent.LookX, 0.0001f);
        Assert.AreEqual(-7f, intent.LookY, 0.0001f);
    }

    [Test]
    public void Sprint_의도가_이동_의도로_전달된다()
    {
        PlayerInputData data = new PlayerInputData();

        MoveIntent intent = PlayerInputMapper.ToMoveIntent(data, true, false);

        Assert.IsTrue(intent.sprintHeld);
    }

    [Test]
    public void Jump_의도가_이동_의도로_전달된다()
    {
        PlayerInputData data = new PlayerInputData();

        MoveIntent intent = PlayerInputMapper.ToMoveIntent(data, false, true);

        Assert.IsTrue(intent.jumpPressed);
    }

    [Test]
    public void PlayerInputButton의_기존_비트_위치는_보존된다()
    {
        Assert.AreEqual(0, (int)PlayerInputButton.Jump);
        Assert.AreEqual(1, (int)PlayerInputButton.Sprint);
        Assert.AreEqual(2, (int)PlayerInputButton.Interact);
    }
}
