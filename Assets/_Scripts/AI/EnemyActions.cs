using NUnit.Framework;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;
[System.Serializable]

public class EnemyActions : MonoBehaviour
{
    public enum ActionType
    {
        MOVING,
        ATTACKING,
        ABILITY,
        //add more as needed
    }
    public ActionType actionType;
/*    public GameObject target1;
    public GameObject target2;*/
    Pathfinding pf;
    UnitStatSheet unitStats;
    public bool enemyTurn=false;
    public List<Cell> pathToTake;
    Vector2 currentPos;
    Vector2 newPos;
    bool isMoving=false;
    int effectiveRange;
    public bool needsToMove = false;
    public GameObject bestTarget;
    Lerping lerp;
    private List<GameObject> unitsInRange=new List<GameObject>();

    public static event Action EndedThisEnemyUnitTurn;
    private void Awake()
    {
        pf = gameObject.GetComponent<Pathfinding>();
        unitStats = GetComponent<UnitStatSheet>();
    }

    private void Start()
    {
        effectiveRange = (int)unitStats.Movement.Value + (int)unitStats.AttackRange.Value;
        lerp = gameObject.GetComponent<Lerping>();
    }

    public void MoveEnemy()
    {
        print("Going into Move Enemy");
        bestTarget = GetPathingTarget();
        if (needsToMove||actionType==ActionType.MOVING)//check logic, could be a bug here
        {
            pf.FindPath(currentPos, (Vector2)bestTarget.transform.position);
            pathToTake = pf.path;
            StartCoroutine(TryLerp());
        }
        else
        {
            if (actionType == ActionType.ATTACKING) { 
                Attack(); 
            }
            else if (actionType == ActionType.ABILITY)
            {
                //do the things
            }
        }
    }

    GameObject GetPathingTarget()
    {
        print("Going into Pathing target");
        int closestDistance = int.MaxValue;
        GameObject closestUnit = gameObject;
        //Pathfind to each Player Unit > Find best target of units in range
        //List<Tuple<int,List<Cell>>> costAndPathsPairs=new List<Tuple<int,List<Cell>>>();
        List<(int cost, List<Cell> path)>costAndPathsPairs=new List<(int cost, List<Cell> path)>(); 
        foreach (GameObject playerUnit in GameStateManager.Instance.playerUnits)
        {
            pf.FindPath(currentPos, playerUnit.transform.position);
            costAndPathsPairs.Add((pf.maxCost,pf.path));
            if (pf.maxCost <= effectiveRange)
            {
                unitsInRange.Add(playerUnit);
                //Eventually will add weights for unit prioritization (i.e: check for kills, check for max damage, check for types of units, etc.)
            }
        }
        //we can sort the list for high to low cost or low to high-cost paths, reverse line below for high to low
        costAndPathsPairs.Sort((a,b)=>a.cost.CompareTo(b.cost));
        if (unitsInRange.Count <= 0)
        {//we have a bug if the list is empty, find a workaround
            actionType = ActionType.MOVING;
        }
        else
        {
            float distance = pf.ManhattanDistance(transform.position, unitsInRange[0].transform.position);
            if(distance >unitStats.AttackRange.Value)needsToMove=true;
            else needsToMove=false;
            actionType = ActionType.ATTACKING;
            
            //Prob add more detail to this later so that instead of it being true/false to attack or move it would instead still be false to move but true would
            //go on to the next step of logic checking whether they should attack or use an ability
        }
        
        return (unitsInRange[0]);//for now just returning first in list
    }

    bool IsBestTargetInAttackRange(int distance)
    {
        print("Going into BestTarget");
        if (distance > unitStats.AttackRange.Value) needsToMove = true;
        else needsToMove = false;
        
        if (distance <= effectiveRange) {
            return true; 
        }
        else return false;
    }

    private void Update()
    {
        if (!isMoving) currentPos = gameObject.transform.position;
    }
    IEnumerator TryLerp()
    {
        //TODO make sure units cannot stack in the same grid
        int tilesMoved = 0;
        while (pathToTake.Count > 0)
        {
            
            if (pathToTake.Count < unitStats.AttackRange.Value && actionType == ActionType.ATTACKING) break; //Enemy reached their max attack range away from target
            Cell c = pathToTake[0];
            newPos = c.worldPosition;
            if (tilesMoved +(int)c.cost> unitStats.Movement.Value) break; //Enemy reached max movement--Using > instead of >= makes the enemy move their full movement despite us having logic that makes them stop 1 early elsewhere
            lerp.SetValues(newPos);
            yield return StartCoroutine(lerp.LerpRoutine());
            //bool testB = true;
            //while (testB)
            //{
            //    testB = lerp.isLerping;
            //}
            //while (lerpTimer < lerpTime)
            //{
            //    lerpTimer += Time.deltaTime;
            //    float percent = lerpTimer / lerpTime;
            //    transform.position = Vector2.Lerp(currentPos, newPos, percent);
            //    yield return null;
            //}
            tilesMoved++;
            tilesMoved += (int)c.cost;
            //transform.position = newPos;
            currentPos = newPos;
            pathToTake.Remove(pathToTake[0]);
        }
        if (actionType == ActionType.ATTACKING) Attack(); //I'm putting this here for now, later we might want to break it up and leave this class to just handle movement?
        else
        {
            EndedThisEnemyUnitTurn?.Invoke();
        }
    }
  

    void Attack()
    {
        CombatHandler.Instance.CombatCalc(unitStats, bestTarget.GetComponent<UnitStatSheet>());
        CombatHandler.Instance.RunCombatCalc();
        EndedThisEnemyUnitTurn?.Invoke();
    }
}
