using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public enum TimeOfDay
{
    Beginning,
    Middle,
    End
}

public class CustomerLineManager : Singleton<CustomerLineManager>
{
    public Customer CurrentCustomer => _customer;

    private TimeOfDay _timeOfDay;
    private Queue<Conversation> _beginningCustomers;
    private Queue<Conversation> _middleCustomers;
    private Queue<Conversation> _endCustomers;
    private Customer _customer;
    private Boolean _firstCustomer = true;

    [SerializeField] private Transform _entrance;
    [SerializeField] private Transform _counter;
    [SerializeField] private Transform _exit;

    public void GenerateQueues()
    {
        InteractionSet interactions = ProgressionManager.Instance.GetInteractions();
        _beginningCustomers = new Queue<Conversation>(interactions.BeginInteractions.SelectMany(list => list));
        _middleCustomers = new Queue<Conversation>(interactions.MiddleInteractions.SelectMany(list => list));
        _endCustomers = new Queue<Conversation>(interactions.EndInteractions.SelectMany(list => list));
    }

    public void SetTime(TimeOfDay time)
    {
        _timeOfDay = time;
    }

    public void ItemTaken()
    {
        WaitForOrderOrAdvance();
    }

    private void WaitForOrderOrAdvance()
    {
        if (_timeOfDay == TimeOfDay.Middle && _customer.customerData.orders.Count > 0)
        {
            _customer.EnablePatienceTimer(true);
        }
        else
        {
            Advance();
        }
    }

    public void Advance(bool refused = false)
    {
        if (_customer != null)
        {
            GameObject customerGameObject = _customer.gameObject;
            if (refused) Destroy(customerGameObject);
            else _customer.Movement.WalkTo(_exit.position, 6f, () => Destroy(customerGameObject));
        }

        CustomerData customerData;
        CustomerDialogue dialogue;

        if (_timeOfDay == TimeOfDay.Beginning)
        {
            if (_beginningCustomers.Count == 0)
            {
                AudioManager.Instance.ReturnToNormalMusic();
                SetupManager.Instance.StartSetupPhase();
                return;
            }

            Conversation conversation = _beginningCustomers.Dequeue();
            customerData = conversation.Customer;
            dialogue = DialogueManager.Instance.LoadCustomerDialogue(conversation.ConversationJson);
        }
        else if (_timeOfDay == TimeOfDay.Middle)
        {
            if (SetupManager.Instance.TimeLimitReached)
            {
                AudioManager.Instance.ReturnToNormalMusic();
                SetupManager.Instance.EndCookingPhase();
                return;
            }

            if (_middleCustomers.Count == 0)
            {
                customerData = CustomerManager.Instance.GenerateCustomerData();
                dialogue = DialogueManager.Instance.SelectGeneralDialogue(customerData);
            }
            else
            {   
                Conversation conversation = _middleCustomers.Dequeue();
                customerData = Instantiate(conversation.Customer);
                dialogue = DialogueManager.Instance.LoadCustomerDialogue(conversation.ConversationJson);

                if (customerData.id == "TutorialSpoiled")
                {
                    CustomerData random = CustomerManager.Instance.GenerateCustomerData();
                    customerData.sprites = random.sprites;
                    customerData.faceOffset = random.faceOffset;
                    CustomerOrderDatabase.Instance.GenerateCustomerOrder(customerData);
                }

                if (customerData.orders.Count == 0 && DialogueManager.Instance.ExpectsDish(dialogue))
                {
                    CustomerOrderDatabase.Instance.GenerateCustomerOrder(customerData);
                }

                if (customerData.orders.Count > 1)
                {
                    customerData.orders.RemoveRange(1, customerData.orders.Count - 1);
                }
            }
        }
        else
        {
            if (_endCustomers.Count == 0)
            {
                AudioManager.Instance.ReturnToNormalMusic();
                SetupManager.Instance.FinishDay();
                return;
            }

            Conversation conversation = _endCustomers.Dequeue();
            customerData = conversation.Customer;
            dialogue = DialogueManager.Instance.LoadCustomerDialogue(conversation.ConversationJson);
        }

        if (customerData.tier == CustomerData.Tier.SemiKey)
        {
            StoryManager.Instance.SeeSemikey(customerData);

            // Rejected semikey characters should not return
            if (StoryManager.Instance.IsRejectedSemikey(customerData))
            {    
                Advance();
                return;
            }
        }

        _customer = CustomerManager.Instance.GenerateCustomer(customerData);
        _customer.SetDialogue(dialogue);

        if (!customerData.keyMusicEvent.IsNull) AudioManager.Instance.PlayCharacterMusic(customerData.keyMusicEvent);
        else AudioManager.Instance.ReturnToNormalMusic();

        _customer.transform.position = new Vector3(
            _entrance.position.x, 
            _customer.transform.position.y, 
            _customer.transform.position.z
        );

        if (_firstCustomer == false)
        {
            AudioManager.Instance.PlaySFX("OrderBellNew");            
        } 
        else
        {
            _firstCustomer = false;
        }


        _customer.Movement.WalkTo(
            _counter.position,
            2f,
            () => DialogueManager.Instance.PlayDialogue(
                dialogue.Intro,
                _customer.customerData, 
                () => {
                    List<DialogueItemData> items = _customer.GivesItem();
                    if (items != null && items.Count > 0) ItemManager.Instance.GiveItems(items);
                    else WaitForOrderOrAdvance();
                }
            )
        );
    }
}
