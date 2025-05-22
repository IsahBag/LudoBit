using System;
using Microsoft.Unity.VisualStudio.Editor;
using TMPro;
using UnityEngine;

public class BonusSystem : MonoBehaviour
{

    public TMP_Text bonusNameTxt;
    public TMP_Text bonusDescription;
    public Image BonusBackground;
    enum BonusType
    {
        NoBonus,
        BonusDiceNumber,
        BonusDiceRoll,
        BonusPawnStep
    }

    public BonusBackground bonusBackground;

    public static BonusSystem instance;
    private BonusType bonus = BonusType.NoBonus;
    private int diceNumber = 0;
    private bool extraDiceRoll = false;
    private static int BONUSSTEP = 4;
    private int roll = 1;
    private int moveCount = 1;


    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        changeBonus();
    }


    public void resetMoveCount()
    {
        moveCount = 1;
    }

    public void verifyMoveCount(String next)
    {
        if (next == null)
        {
            if (moveCount < 4)
            {
                moveCount++;
            }
            else
            {
                resetMoveCount();
                changeBonus();
            }

            bonusBackground.changeSprite(moveCount - 1);
        }
    }

    public void changeBonus()
    {
        resetAllBonus();
        bonus = (BonusType)UnityEngine.Random.Range(1, 4);

        switch (bonus)
        {
            case BonusType.BonusDiceNumber:
                bonusDiceNumber();
                break;
            case BonusType.BonusDiceRoll:
                bonusDiceRoll();
                break;
            case BonusType.BonusPawnStep:
                bonusPawnStep();
                break;
            default:
                break;
        }

        Debug.Log("O Bônus da vez é: " + bonus);
    }

    private void bonusDiceNumber()
    {
        bonusNameTxt.text = "Jogada Bonus";
        bonusDescription.text = "Adiciona +2 Ao Dado, sendo o\nmáximo de 6";

        diceNumber = 2;
    }

    public int applyBonusDiceNumberToRoll(int roll)
    {
        if (bonus == BonusType.BonusDiceNumber)
        {
            int sum = roll + diceNumber;

            if (roll == 6 || sum > 6)
            {
                return 6;
            }
            else
            {
                return sum; 
            }
        }
        return roll;
    }

    private void bonusDiceRoll()
    {
        bonusNameTxt.text = "Jogada Adicional";
        bonusDescription.text = "Pode jogar o dado novamente\ncaso não consiga mover \nnenhum peão";

        extraDiceRoll = true;
    }

    public void resetAllBonus()
    {
        diceNumber = 0;
        extraDiceRoll = false;
    }

    public int getBonusDiceNumber()
    {
        return diceNumber;
    }

    public bool isExtraDiceRoll()
    {
        if (extraDiceRoll && roll == 1)
        {
            roll--;
            return true;
        }

        roll = 1;
        return false;
    }

    private void bonusPawnStep()
    {
        bonusNameTxt.text = "Movimento Adicional";
        bonusDescription.text = "Se movimenta +4 casas, não conta\ncomo bônus ao dado";
    }

    public int applyExtraStepForPawn(int steps)
    {
        if (bonus == BonusType.BonusPawnStep)
        {
            return (steps + BONUSSTEP);
        }
        else
        {
            return steps;
        }
    }

    public int currentBonus()
    {
        return (int)bonus;
    }
}
