using System;
using UnityEngine;

public class TankController
{
    private TankModel tankModel;
    private TankView tankView;

    private Rigidbody rb;
    private TankHealthUI healthUI;

    public TankController(TankModel _tankModel, TankView _tankView, Vector3 position)
    {
        tankModel = _tankModel;
        tankView = GameObject.Instantiate<TankView>(_tankView, position, Quaternion.identity);
        healthUI = tankView.HealthUI;

        rb = tankView.GetRigidbody();

        tankView.SetTankController(this);

        tankView.ChangeColor(tankModel.color);
        SetTankScale(tankModel.scale);
        UpdateHealthUI();
    }

    public void TakeDamage(float damage)
    {
        if (IsDead()) return;

        tankModel.TakeDamage(damage);

        UpdateHealthUI();

        if (IsDead())
        {
            tankView.DetachCam();
            tankView.PlayeExplosion();
            tankView.DisableTank();
        }
    }

    public void Fire(float velocity)
    {
        tankView.Fire(velocity, tankModel.shellType);
        tankView.PlayFireClip();
    }

    private void UpdateHealthUI()
    {
        healthUI.UpdateHealth(tankModel.CurrentHealth, tankModel.MaxHealth);
    }

    public void Move(float movement)
    {
        rb.velocity = tankView.transform.forward * movement * tankModel.MovementSpeed;
    }

    public void Rotate(float rotation)
    {
        Vector3 vector = new Vector3(0.0f, rotation * tankModel.RotationSpeed, 0.0f);
        Quaternion deltaRotation = Quaternion.Euler(vector * Time.fixedDeltaTime);
        rb.MoveRotation(rb.rotation * deltaRotation);
    }

    public void SetTankScale(Vector3 scale) => tankView.transform.localScale = scale;

    public TankModel GetTankModel() => tankModel;

    public TankView GetTankView() => tankView;

    public bool IsDead()
    {
        return tankModel.IsDead;
    }

    public void UpdateScore(float tankPoints)
    {
        //UpdateUI
        //UpdateScore
    }
}