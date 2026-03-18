using UnityEngine;
using System.Collections;
using System.Collections.Generic;

namespace SoftKitty
{
    /// <summary>
    /// CombatDamage inherits from GraphInstance and adds specific functionality for handling damage detection and dealing damage in combat scenarios.
    /// You can take this as an example create your own script inherits from GraphInstance, using GraphObject to achieve unique function.
    /// </summary>
    public class CombatDamage : GraphInstance
    {
        #region Variables
        public List<DynamicFloat> DynamicFloatList = new List<DynamicFloat>();
        public EntityComponent TargetEntity;
        public EntityComponent DealerEntity;
        public bool Enable = true;
        public float DamageCoolDown = 0.2F;
        public bool PhysicsDetection = false;
        public enum PhysicsTypes
        {
            Trigger_Collider,
            Rigidbody_Collider,
            Raycast,
            SphereCast,
            Overlap_Sphere,
            Overlap_Capsule
        }
        public PhysicsTypes PhysicsType;
        public int PhysicsInterval = 1;
        public LayerMask PhysicsLayerMask;
        public List<Collider> mColliders = new List<Collider>();
        public Rigidbody mRigid;
        public List<string> TagFilter = new List<string>();
        public float Distance=1F;
        public float Radius=0.2F;
        public Vector3 DirOffset = new Vector3(0F, 0F, 1F);
        public Vector3 PosOffset = new Vector3(0F, 0F, 0.5F);
        public bool IgnoreTriggerColliders = false;
        public bool PhysicsPreview = true;
        public enum ProjectileModes
        {
            Disable,
            ScriptDrive,
            PhysicsDrive
        }
        public ProjectileModes ProjectileMode;
        public float ProjectileGravity = 1F;
        public bool ProjectileUseGravity = true;
        public float ProjectileSpeed = 40F;
        public float ProjectileLife = 8F;
        public bool DestroyOnHitGround = true;
        public bool DestroyOnHitTarget = true;
        public GameObject ExhaustedPrefab;
        public GameObject HitGroundEffectPrefab;
        public GameObject HitTargetEffectPrefab;
        public bool AutoSeekingTarget=false;
        public float SeekingRadius = 20F;
        public float SeekingAngularVelocity = 150F;
        public bool LaunchOnStart = true;
        public AnimationCurve ProjectileSpeedCurve=new AnimationCurve();
        #endregion

        #region Internal Methods
        [HideInInspector]
        public bool ui_optionalRef = false;
        [HideInInspector]
        public bool ui_physics = false;
        [HideInInspector]
        public bool ui_projectile = false;
        private Coroutine AutoDisableCo;
        private Dictionary<EntityComponent, float> DamagedEntities = new Dictionary<EntityComponent, float>();
        private List<EntityComponent> PendingRemoveEntities = new List<EntityComponent>();
        private List<EntityComponent> DamagedEntitiesKeys = new List<EntityComponent>();
        private Entity instanceEntity;
        private bool projectileLaunched = false;
        private EntityComponent seekingTarget;
        private float life = 0F;

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            if (Application.isPlaying) return;
            if (PhysicsDetection && PhysicsPreview && PhysicsType != PhysicsTypes.Trigger_Collider && PhysicsType != PhysicsTypes.Rigidbody_Collider)
            {
                Color _oriColor = Gizmos.color;
                Gizmos.color = Color.green;
                switch (PhysicsType) {
                    case PhysicsTypes.Raycast:
                        Gizmos.DrawLine(GetPhysicsPos(), GetPhysicsPos() + GetPhysicsDir() * Distance);
                        break;
                    case PhysicsTypes.SphereCast:
                        Gizmos.DrawWireSphere(GetPhysicsPos(), Radius);
                        Gizmos.DrawLine(GetPhysicsPos()-transform.right* Radius, GetPhysicsPos() + GetPhysicsDir() * Distance - transform.right * Radius);
                        Gizmos.DrawLine(GetPhysicsPos() + transform.right * Radius, GetPhysicsPos() + GetPhysicsDir() * Distance + transform.right * Radius);
                        Gizmos.DrawLine(GetPhysicsPos() - transform.up * Radius, GetPhysicsPos() + GetPhysicsDir() * Distance - transform.up * Radius);
                        Gizmos.DrawLine(GetPhysicsPos() + transform.up * Radius, GetPhysicsPos() + GetPhysicsDir() * Distance + transform.up * Radius);
                        Gizmos.DrawWireSphere(GetPhysicsPos() + GetPhysicsDir() * Distance, Radius);
                        break;
                    case PhysicsTypes.Overlap_Capsule:
                        Gizmos.DrawWireSphere(GetPhysicsPos(), Radius);
                        Gizmos.DrawLine(GetPhysicsPos() - transform.right * Radius, GetPhysicsPos() + GetPhysicsDir() * Distance - transform.right * Radius);
                        Gizmos.DrawLine(GetPhysicsPos() + transform.right * Radius, GetPhysicsPos() + GetPhysicsDir() * Distance + transform.right * Radius);
                        Gizmos.DrawLine(GetPhysicsPos() - transform.up * Radius, GetPhysicsPos() + GetPhysicsDir() * Distance - transform.up * Radius);
                        Gizmos.DrawLine(GetPhysicsPos() + transform.up * Radius, GetPhysicsPos() + GetPhysicsDir() * Distance + transform.up * Radius);
                        Gizmos.DrawWireSphere(GetPhysicsPos() + GetPhysicsDir() * Distance, Radius);
                        break;
                    case PhysicsTypes.Overlap_Sphere:
                        Gizmos.DrawWireSphere(GetPhysicsPos(), Radius);
                        break;
                }
                Gizmos.color = _oriColor;
            }
        }
#endif
        IEnumerator AutoDisableLater(float _time)
        {
            yield return new WaitForSeconds(_time);
            SetEnable(false);
        }
        
        private void VerifyObject(GameObject obj)
        {
            EntityComponent _entity = GetTarget(obj);
            if (_entity!=null){
                if (DamageCoolDown > 0F && DamagedEntities.ContainsKey(_entity)) return;
                if (DamageCoolDown > 0F) DamagedEntities.Add(_entity, DamageCoolDown);
                DealDamage(_entity.mData);
            }
        }

        private EntityComponent GetTarget(GameObject obj)
        {
            EntityComponent _entity = null;
            if (obj.GetComponent<EntityComponent>())
                _entity = obj.GetComponent<EntityComponent>();
            else if (obj.GetComponentInChildren<EntityComponent>())
                _entity = obj.GetComponentInChildren<EntityComponent>();
            else if (obj.GetComponentInParent<EntityComponent>())
                _entity = obj.GetComponentInParent<EntityComponent>();

            if (_entity != null && _entity.mData != null && _entity.hasMatchingTag(TagFilter)) return _entity;
            return null;
        }

        private Vector3 GetPhysicsPos()
        {
            return transform.position + transform.rotation * PosOffset;
        }
        private Vector3 GetPhysicsDir()
        {
            return (transform.rotation * DirOffset).normalized;
        }
        public void UpdateInstanceEntity()
        {
            instanceEntity.Position = transform.position;
            instanceEntity.Forward = transform.forward;
            instanceEntity.Scale = transform.localScale;
        }

        public override void Init()
        {
            base.Init();
            if (currentRootInstance != null)
            {
                mRuntime.RootState.RootInstance = gameObject;
                foreach (var obj in currentRootInstance.Handlers) obj.Init();
                foreach (var obj in currentRootInstance.ConditionGroups) obj.Init();
                instanceEntity = new Entity();
                instanceEntity.uid = "instance";
                mRuntime.RootState.SetInvolvedEntity("Instance", instanceEntity);
                inited = true;
            }
        }

        #endregion

        #region MonoBehaviour
        public override void Start()
        {
            base.Start();
            SetEnable(Enable);
            if (ProjectileMode!= ProjectileModes.Disable && LaunchOnStart) Launch();
        }

        public virtual void OnEnable()
        {
            if (ProjectileMode != ProjectileModes.Disable && LaunchOnStart) Launch();
        }
        public virtual void Update()
        {
            if (DamageCoolDown > 0F)
            {
                PendingRemoveEntities.Clear();
                DamagedEntitiesKeys.Clear();
                DamagedEntitiesKeys.AddRange(DamagedEntities.Keys);
                foreach (var _key in DamagedEntitiesKeys)
                {
                    DamagedEntities[_key] = Mathf.MoveTowards(DamagedEntities[_key], 0F, Time.deltaTime);
                    if (DamagedEntities[_key] <= 0F) PendingRemoveEntities.Add(_key);
                }
                foreach (var _key in PendingRemoveEntities)
                {
                    if (DamagedEntities.ContainsKey(_key)) DamagedEntities.Remove(_key);
                }
                DamagedEntitiesKeys.Clear();
                PendingRemoveEntities.Clear();
            }
        }
        public virtual void FixedUpdate()
        {
            PhysicsCast();
            if (projectileLaunched && ProjectileMode != ProjectileModes.Disable)
            {
                life += Time.fixedDeltaTime;

                if (AutoSeekingTarget)
                {
                    if (seekingTarget == null)
                    {
                        Collider[] _cols = Physics.OverlapSphere(transform.position,SeekingRadius, PhysicsLayerMask, IgnoreTriggerColliders ? QueryTriggerInteraction.Ignore : QueryTriggerInteraction.Collide);
                        foreach (var obj in _cols)
                        {
                            EntityComponent _target = GetTarget(obj.gameObject);
                            if (_target!=null) {
                                if (seekingTarget != null)
                                {
                                    if (Vector3.Angle(transform.forward, (_target.Position - transform.position).normalized) < Vector3.Angle(transform.forward, (seekingTarget.Position - transform.position).normalized)) {
                                        seekingTarget = _target;
                                    }
                                }
                                else
                                {
                                    seekingTarget = _target;
                                }
                            }
                        }
                    }
                    else
                    {
                        Quaternion _rot = Quaternion.LookRotation((seekingTarget.Position+Vector3.up*0.5F-transform.position).normalized);
                        transform.rotation = Quaternion.RotateTowards(transform.rotation, _rot,SeekingAngularVelocity*Time.fixedDeltaTime);
                    }
                }

                if (life >= ProjectileLife)
                {
                    if (ExhaustedPrefab != null)
                    {
                       GameObject _newEffect=  Instantiate(ExhaustedPrefab, transform.position, Quaternion.identity);
                        _newEffect.SetActive(true);
                    }
                    Destroy(gameObject);
                }
                else if (ProjectileMode == ProjectileModes.ScriptDrive)
                {
                    transform.position += transform.forward * Mathf.Max(1F, ProjectileSpeed * ProjectileSpeedCurve.Evaluate(Mathf.Clamp01(life/ProjectileLife)))*Time.fixedDeltaTime;
                    Vector3 _dir = transform.forward + Vector3.down * ProjectileGravity * 0.1F * Time.fixedDeltaTime;
                    
                    transform.forward = _dir.normalized;
                    
                }
                if (DestroyOnHitGround || HitGroundEffectPrefab)
                {
                    RaycastHit hit;
                    if (Physics.SphereCast(transform.position, 0.1F, transform.forward, out hit, 1F, SGD_Settings.Instance.GroundLayer, QueryTriggerInteraction.Ignore))
                    {
                        CheckingGround(hit.collider.gameObject, hit.point);
                    }
                }
            }
        }

        private void CheckingGround(GameObject _obj, Vector3 _point)
        {
            if ((SGD_Settings.Instance.GroundLayer & (1 << _obj.layer)) != 0)
            {
                if (HitGroundEffectPrefab != null)
                {
                   GameObject _newEffect=  Instantiate(HitGroundEffectPrefab, _point, Quaternion.identity);
                    _newEffect.SetActive(true);
                }
                if (DestroyOnHitGround) Destroy(gameObject, Mathf.Clamp(DamageCoolDown * 0.8F, Time.fixedDeltaTime * 2F, 0.3F));
            }
        }

        public virtual void OnCollisionEnter(Collision collision)
        {
            if (projectileLaunched && ProjectileMode != ProjectileModes.Disable && (DestroyOnHitGround || HitGroundEffectPrefab)) CheckingGround(collision.collider.gameObject, collision.contacts[0].point);
            if (!PhysicsDetection || PhysicsType != PhysicsTypes.Rigidbody_Collider || !Enable) return;
            if (collision.collider != null && (!collision.collider.isTrigger || !IgnoreTriggerColliders) && (PhysicsLayerMask & (1 << collision.collider.gameObject.layer)) != 0) VerifyObject(collision.collider.gameObject);
            
        }

        public virtual void OnTriggerEnter(Collider other)
        {
            if (projectileLaunched && ProjectileMode != ProjectileModes.Disable && (DestroyOnHitGround || HitGroundEffectPrefab)) CheckingGround(other.gameObject, transform.position);
            if (!PhysicsDetection || PhysicsType != PhysicsTypes.Trigger_Collider || !Enable) return;
            if ((!other.isTrigger || !IgnoreTriggerColliders) && (PhysicsLayerMask & (1 << other.gameObject.layer)) != 0) VerifyObject(other.gameObject);
           
        }
        #endregion

        #region Methods
        /// <summary>
        /// Enables or disables damage detection.
        /// </summary>
        /// <param name="_eanble"></param>
        public void SetEnable(bool _eanble)
        {
            Enable = _eanble;
            foreach (var obj in mColliders)
            {
                if(obj) obj.enabled = Enable;
            }
            if(mRigid) mRigid.isKinematic = (PhysicsType == PhysicsTypes.Trigger_Collider || !Enable);
            if (Enable) {
                PhysicsCast();
            }
        }
        /// <summary>
        /// Enables damage detection and automatically disables it after a specified number of seconds.
        /// </summary>
        /// <param name="_autoDisableAfterSeconds"></param>
        public void SetEnable(float _autoDisableAfterSeconds)
        {
            SetEnable(true);
            if (AutoDisableCo != null) StopCoroutine(AutoDisableCo);
            AutoDisableCo=StartCoroutine(AutoDisableLater(_autoDisableAfterSeconds));
        }

        /// <summary>
        /// Launch the projectile to its current forward direction. The damage detection will be enabled in the same time.
        /// </summary>
        public void Launch() {
            Launch(transform.forward);
        }

        /// <summary>
        /// Launch the projectile to the specified direction. The damage detection will be enabled in the same time.
        /// </summary>
        /// <param name="_direction"></param>
        public void Launch(Vector3 _direction) {
            if (projectileLaunched) return;
            transform.parent = null;
            transform.forward = _direction;
            seekingTarget = null;
            life = 0F;
            if (ProjectileMode == ProjectileModes.PhysicsDrive && mRigid!=null)
            {
                mRigid.useGravity = ProjectileUseGravity;  
                //mRigid.linearVelocity = Vector3.zero;
                mRigid.AddForce(transform.forward * ProjectileSpeed * mRigid.mass, ForceMode.Impulse);
            }
            SetEnable(true);
            projectileLaunched = true;
            if (SGD_Settings.Instance.DebugLevel >= 2) Debug.Log("<CombatDamage> -> Launch(" + _direction+") > "+gameObject.name);
        }

        /// <summary>
        /// Perform a Physics detection for Raycast|SphereCast|Overlap_Sphere|Overlap_Capsule
        /// </summary>
        public void PhysicsCast()
        {
            if (!PhysicsDetection || PhysicsType == PhysicsTypes.Trigger_Collider || PhysicsType == PhysicsTypes.Rigidbody_Collider || Time.frameCount % PhysicsInterval != 0 || !Enable) return;
            RaycastHit hit;
            switch (PhysicsType)
            {
                case PhysicsTypes.Raycast:
                    if (Physics.Raycast(GetPhysicsPos(), GetPhysicsDir(), out hit, Distance, PhysicsLayerMask, IgnoreTriggerColliders ? QueryTriggerInteraction.Ignore : QueryTriggerInteraction.Collide))
                    {
                        VerifyObject(hit.collider.gameObject);
                    }
                    break;
                case PhysicsTypes.SphereCast:
                    if (Physics.SphereCast(GetPhysicsPos(), Radius, GetPhysicsDir(), out hit, Distance, PhysicsLayerMask, IgnoreTriggerColliders ? QueryTriggerInteraction.Ignore : QueryTriggerInteraction.Collide))
                    {
                        VerifyObject(hit.collider.gameObject);
                    }
                    break;
                case PhysicsTypes.Overlap_Sphere:
                    Collider[] _cols = Physics.OverlapSphere(GetPhysicsPos(), Radius, PhysicsLayerMask, IgnoreTriggerColliders ? QueryTriggerInteraction.Ignore : QueryTriggerInteraction.Collide);
                    foreach (var obj in _cols)
                    {
                        VerifyObject(obj.gameObject);
                    }
                    break;
                case PhysicsTypes.Overlap_Capsule:
                    Collider[] _cols2 = Physics.OverlapCapsule(GetPhysicsPos(), GetPhysicsPos() + GetPhysicsDir() * Distance, Radius, PhysicsLayerMask, IgnoreTriggerColliders ? QueryTriggerInteraction.Ignore : QueryTriggerInteraction.Collide);
                    foreach (var obj in _cols2)
                    {
                        VerifyObject(obj.gameObject);
                    }
                    break;
            }
        }
        /// <summary>
        /// Sets a dynamic variable in the visual graph object by its unique UID.
        /// </summary>
        /// <param name="_uid"></param>
        /// <param name="_value"></param>
        public override void SetDynamicValue(string _uid, float _value)
        {
            foreach (var obj in DynamicFloatList)
            {
                if (obj.uid == _uid) obj.value = _value;
            }
            base.SetDynamicValue(_uid, _value);
        }
        /// <summary>
        /// Manually triggers the damage calculation. Triggers are included in the calculation.
        /// </summary>
        public void DealDamage()
        {
            if (!PhysicsDetection && TargetEntity != null && GetTargetEntity() == null) SetTargetEntity(TargetEntity.mData);
            if(DealerEntity!=null && GetDealerEntity() == null) SetDealerEntity(DealerEntity.mData);
            if (GetDealerEntity()==null && DealerEntity==null) {
                if(GetComponentInParent<EntityComponent>()) SetDealerEntity(GetComponentInParent<EntityComponent>().mData);
            }
            if (GetTargetEntity() == null)
            {
                if (SGD_Settings.Instance.DebugLevel > 0) Debug.LogError("<CombatDamage> -> DealDamage() failed: Target Entity is not set.");
                return;
            }
            if (!GetTargetEntity().AvailableForInteraction) return;
            foreach (var obj in DynamicFloatList) SetDynamicValue(obj.uid, obj.value);
            if (projectileLaunched && ProjectileMode != ProjectileModes.Disable)
            {
                if (HitTargetEffectPrefab != null)
                {
                   GameObject _newEffect=  Instantiate(HitTargetEffectPrefab, transform.position, Quaternion.identity);
                    _newEffect.SetActive(true);
                }
                if(DestroyOnHitTarget) Destroy(gameObject,Mathf.Clamp(DamageCoolDown*0.8F,Time.fixedDeltaTime*2F,0.3F));
            }
            bool _success = IfTriggerThenPerformAction();
            if (SGD_Settings.Instance.DebugLevel >= 2) Debug.Log("<CombatDamage> -> DealDamage() > isTriggered:" + _success);
        }
        /// <summary>
        /// Manually deals damage to the provided target. Triggers are included in the calculation.
        /// </summary>
        /// <param name="_target"></param>
        public void DealDamage(Entity _target)
        {
            if (DealerEntity != null && GetDealerEntity() == null) SetDealerEntity(DealerEntity.mData);
            if (GetDealerEntity() == null && DealerEntity == null)
            {
                if (GetComponentInParent<EntityComponent>()) SetDealerEntity(GetComponentInParent<EntityComponent>().mData);
            }
            SetTargetEntity(_target);
            UpdateInstanceEntity();
            DealDamage();
        }
        /// <summary>
        /// Manually deals damage to the provided target with the provided dealer. Triggers are included in the calculation.
        /// </summary>
        /// <param name="_dealer"></param>
        /// <param name="_target"></param>
        public void DealDamage(Entity _dealer, Entity _target)
        {
            SetDealerEntity(_dealer);
            SetTargetEntity(_target);
            UpdateInstanceEntity();
            DealDamage();
        }

        /// <summary>
        /// Ignores all triggers and directly performs all actions. An integer hash is required for caching the result.
        /// </summary>
        /// <param name="_hash"></param>
        public void PerformAction(int _hash)
        {
            if (!inited) return;
            mRuntime.Hash = _hash;
            currentRootInstance.RunActions(this, mRuntime);
        }
        /// <summary>
        /// Returns whether all trigger nodes are triggered. An integer hash is required for caching the result.
        /// </summary>
        /// <param name="_hash"></param>
        /// <returns></returns>
        public bool isTriggered(int _hash)
        {
            if (!inited) return false;
            ResetRuntime();
            mRuntime.Hash = _hash;
            bool _result = true;
            
            foreach (var obj in currentRootInstance.ActiveTriggers)
            {
                if (SGD_Settings.Instance.DebugLevel >= 2) Debug.Log("<CombatDamage> -> isTriggered:" +  obj.Uid );
                if (!obj.isActive(mRuntime)) _result = false;
            }
            return _result;
        }
        /// <summary>
        /// Calculates the triggers. If all are triggered, it performs all actions and returns the trigger result.
        /// </summary>
        /// <returns></returns>
        public bool IfTriggerThenPerformAction()
        {
            int _hash = currentRootInstance.GenerateInstanceHash();
            mRuntime.Hash = _hash;
            bool _triggered = isTriggered(_hash);
            if (_triggered) PerformAction(_hash);
#if UNITY_EDITOR
            if (SGD_Settings.Instance.GraphDebugMode)
            {
                StartCoroutine(DebugCo(mRuntime, currentRootInstance.GetLatestDelay()));
                Debug.Log(currentRootInstance.GenerateGraphDebugText("****This is a debug text of [" + gameObject.name + "] DealDamage() with GraphObject[" + mGraph.name + "], copy this text and paste in the Debug panel of 'Graph View' window.****", mRuntime));
            }
#endif
            return _triggered;
        }
        #endregion

        IEnumerator DebugCo(GraphRuntimeState _runtime, float _delay)
        {
            yield return new WaitForSeconds(_delay);
            yield return 1;
            Debug.Log(currentRootInstance.GenerateGraphDebugText("****This is a debug text of [" + gameObject.name + "] DealDamage() with GraphObject[" + mGraph.name + "], copy this text and paste in the Debug panel of 'Graph View' window.****", _runtime));
        }
    }
}
