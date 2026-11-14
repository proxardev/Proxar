
using MongoDB.Bson.Serialization.Attributes;
using Proxar.Entity.Interfaces;
using Proxar.MongoDBExtension;
using Proxar.MongoDBExtension.Interfaces;
using System.Runtime.Serialization;
using Tea.Utils;

namespace Proxar.Entity;


public partial class EntityBase
{

    [IgnoreDataMember]
    [BsonIgnore]
    public long InstanceId
    {
        get;
        internal set;
    }

    [BsonIgnoreIfDefault]
    [BsonDefaultValue(0L)]
    [BsonElement]
    [BsonId]
    public long Id;

    [IgnoreDataMember]
    [BsonIgnore]
    private EntityStatus status = EntityStatus.None;

    [IgnoreDataMember]
    [BsonIgnore]
    protected ushort DatabaseConfigId { get; set; } = 0;

    [IgnoreDataMember]
    [BsonIgnore]
    protected EntityBase? parent;

    [IgnoreDataMember]
    [BsonIgnore]
    private Dictionary<long, EntityBase>? children;


    [IgnoreDataMember]
    [BsonElement("Children")]
    [BsonIgnoreIfNull]
    private HashSet<EntityBase>? childrenDB;

    [IgnoreDataMember]
    [BsonIgnore]
    private Dictionary<Type, EntityBase>? components;

    [IgnoreDataMember]
    [BsonElement("Component")]
    [BsonIgnoreIfNull]
    private HashSet<EntityBase>? stroeDBComponents;

    [IgnoreDataMember]
    [BsonIgnore]
    private bool IsComponent
    {
        get => this.HasFlag(EntityStatus.IsComponentFlag);
        set
        {
            if (value)
            {
                this.SetFlag(EntityStatus.IsComponentFlag);
            }
            else
            {
                this.RemoveFlag(EntityStatus.IsComponentFlag);
            }
        }
    }

    public void SetFlag(EntityStatus flag)
    {
        this.status |= flag;
    }

    public void RemoveFlag(EntityStatus flag)
    {
        this.status &= ~flag;
    }
    public bool HasFlag(EntityStatus flag)
    {
        return (this.status & flag) == flag;
    }

    public bool IsDisposed()
    {
        return InstanceId == 0;
    }

    public void SetParent(EntityBase entity)
    {
        parent = entity;
    }

    public T? GetParent<T>() where T : EntityBase
    {
        return this.parent as T;
    }

    private void AddToChildren(EntityBase entity)
    {
        if (this.children == null)
        {
            this.children = new Dictionary<long, EntityBase>();
        }
        this.children.Add(entity.Id, entity);
        this.AddToChildrenDB(entity);
    }

    private void RemoveFromChildren(EntityBase entity)
    {
        if (this.children == null)
        {
            return;
        }

        this.children.Remove(entity.Id);
        this.RemoveFromChildrenDB(entity);
        if (entity is ISerializeToEntity
            && this.childrenDB != null)
        {
            this.childrenDB.Remove(entity);
        }

    }

    private void AddToChildrenDB(EntityBase entity)
    {
        if (!(entity is ISerializeToEntity))
        {
            return;
        }
        if (this.childrenDB == null)
        {
            this.childrenDB = new HashSet<EntityBase>();
        }
        this.childrenDB.Add(entity);
    }

    private void RemoveFromChildrenDB(EntityBase entity)
    {
        if (!(entity is ISerializeToEntity))
        {
            return;
        }

        if (this.childrenDB == null)
        {
            return;
        }

        this.childrenDB.Remove(entity);
    }

    public void Dispose()
    {
        if (this.IsDisposed())
        {
            return;
        }
        EntityManagerActorSingleton.Current.UnregisterEntity(InstanceId);
        this.InstanceId = 0;

        this.DisposeResource();
        var parent = this.parent;
        this.parent = null;
        this.DatabaseConfigId = 0;
        if (this.IsComponent)
        {
            parent?.RemoveFromComponent(this);
        }
        else
        {
            parent?.RemoveFromChildren(this);
        }
        IsComponent = false;

        // 清理Component
        if (this.components != null)
        {
            var container = this.components;
            this.components = null;
            this.stroeDBComponents?.Clear();
            this.stroeDBComponents = null;
            foreach (var (t, component) in container)
            {
                component.parent = null;
                component.Dispose();
            }
            container.Clear();
        }

        // 清理Children
        if (this.children != null)
        {
            var container = this.children;
            this.childrenDB?.Clear();
            this.children = null;
            foreach (var (id, entity) in container)
            {
                entity.parent = null;
                entity.Dispose();
            }
            container.Clear();
        }

        status = EntityStatus.None;
    }

    protected virtual void DisposeResource()
    {

    }

    public T? GetChild<T>(long id) where T : EntityBase
    {
        if (this.children == null)
        {
            return null;
        }
        var r = this.children!.Get(id);
        return r as T;
    }

    public List<T>? GetAllChild<T>()
        where T : EntityBase
    {
        if (this.children == null || this.children.Count == 0)
        {
            return null;
        }
        var list = new List<T>();
        foreach (var child in this.children.Values)
        {
            if (child is T res)
            {
                list.Add(res);
            }
        }
        return list;
    }

    private void RemoveFromComponent(EntityBase entity)
    {
        if (this.components == null)
        {
            return;
        }

        this.components.Remove(entity.GetType());

        if (entity is ISerializeToEntity
            && this.stroeDBComponents != null)
        {
            this.stroeDBComponents.Remove(entity);
        }
    }

    public void RemoveComponent<T>() where T : EntityBase
    {
        if (this.IsDisposed())
        {
            return;
        }

        if (this.components == null)
        {
            return;
        }

        Type type = typeof(T);
        RemoveComponent(type);
    }

    private void RemoveComponent(EntityBase component)
    {
        if (this.IsDisposed())
        {
            return;
        }
        Type type = component.GetType();
        RemoveComponent(type);
    }

    public void RemoveComponent(Type type)
    {
        if (this.IsDisposed())
        {
            return;
        }
        var component = this.GetComponent(type);
        if (component == null)
        {
            return;
        }
        this.components!.Remove(type);
        component.Dispose();
    }

    public T? GetComponent<T>() where T : EntityBase
    {
        if (this.components == null)
        {
            return null;
        }
        var type = typeof(T);
        var component = components!.Get(type, null);
        return component as T;
    }

    public EntityBase? GetComponent(Type type)
    {
        if (components == null)
        {
            return null;
        }
        var component = components!.Get(type, null);
        return component as EntityBase;
    }

    private void CheckAddToComponentsStoreDBSet(EntityBase component)
    {
        if (!(component is ISerializeToEntity))
        {
            return;
        }

        if (this.stroeDBComponents == null)
        {
            this.stroeDBComponents = new();
        }

        this.stroeDBComponents.Add(component);
    }

    public EntityBase AddComponent(EntityBase component)
    {
        Type type = component.GetType();
        if (this.components != null && this.components.ContainsKey(type))
        {
            throw new Exception($"{this.GetType().FullName} already has component: {type.FullName}");
        }
        if (components == null)
        {
            components = new Dictionary<Type, EntityBase>();
        }
        if (component.InstanceId == 0)
        {
            component.InstanceId = NewInstanceId();
        }
        component.IsComponent = true;
        component.Id = this.Id;
        component.DatabaseConfigId = DatabaseConfigId;
        component.SetParent(this);
        components.Add(type, component);
        this.CheckAddToComponentsStoreDBSet(component);
        EntityManagerActorSingleton.Current.RegisterEntity(component);
        return component;
    }

    public T AddComponent<T>(bool usePool = false) where T : EntityBase, new()
    {
        var obj = new T();
        return (this.AddComponent(obj) as T)!;
    }

    public T AddComponent<T>(Func<T> factory) where T : EntityBase
    {
        var obj = factory();
        return (this.AddComponent(obj) as T)!;
    }

    public static long NewInstanceId()
    {
        return EntityInstanceInt64IdGeneratorActorSingleton
            .Current.NewId();
    }

    public static long NewId()
    {
        return EntityInt64IdGeneratorActorSingleton.Current
            .NewId();
    }


    public EntityBase AddChild(EntityBase entity)
    {
        if (children != null && children.ContainsKey(entity.Id))
        {
            throw new Exception($"repeat add child {entity.GetType().FullName} {entity.Id}");
        }
        if (entity.InstanceId == 0)
        {
            entity.InstanceId = NewInstanceId();
        }
        entity.DatabaseConfigId = this.DatabaseConfigId;
        entity.SetParent(this);
        AddToChildren(entity);
        EntityManagerActorSingleton.Current.RegisterEntity(entity);
        return entity;
    }

    private void InitChild(EntityBase entity, long id = 0)
    {
        if (id != 0)
        {
            entity.Id = id;
            return;
        }
        entity.Id = NewId();
    }

    public T AddChild<T>() where T : EntityBase, new()
    {
        var entity = new T();
        this.InitChild(entity);
        AddChild(entity);
        return entity;
    }

    public T AddChild<T>(Func<T> factory)
        where T : EntityBase
    {
        var entity = factory();
        this.InitChild(entity);
        AddChild(entity);
        return entity;
    }

    public T AddChildWithId<T>(long id)
        where T : EntityBase, new()
    {

        var entity = new T();
        this.InitChild(entity, id);
        AddChild(entity);
        return entity;
    }

    public T AddChildWithId<T>(long id, Func<T> factory)
        where T : EntityBase, new()
    {
        var entity = factory();
        this.InitChild(entity, id);
        AddChild(entity);
        return entity;
    }

    /*

    public T AddChild<T, TArgs1>(Func<TArgs1, T> factory, TArgs1 args1)
        where T : EntityBase

    public T AddChild<T, TArgs1>(TArgs1 args1)
        where T : EntityBase, IFactoryEntity<T, TArgs1>

    public T AddChildWithId<T, TArgs1>(long id, Func<TArgs1, T> factory, TArgs1 args1)
        where T : EntityBase

    public T AddChildWithId<T, TArgs1>(long id, TArgs1 args1)
        where T : EntityBase, IFactoryEntity<T, TArgs1>

    public T AddComponent<T, TArgs1>(Func<TArgs1, T> factory, TArgs1 args1)
        where T : EntityBase

    public T AddComponent<T, TArgs1>(TArgs1 args1)
        where T : EntityBase, IFactoryEntity<T, TArgs1>

    TArgs1、TArgs2、TArgs3... 重载由生成器生成

        */

    public void RemoveChildById(long id)
    {
        var entity = this.GetChild<EntityBase>(id);
        entity?.Dispose();
    }

    public ushort GetDatabaseConfigId()
    {
        return DatabaseConfigId;
    }

    public string GetCollectionName()
    {
        return this.GetType().Name;
    }



    /// <summary>
    /// entity自身为可存档，返回自�?instanceid
    /// 自身为不可存档，则向上查找第一个为可存档的entity的instanceid
    ///     向上查找次数�?<see cref="ServiceDatabaseConfig.MaxUpwardSearchDocDepth"/> 配置
    /// </summary>
    /// <returns></returns>
    public virtual EntityBase? GetTargetMongoDBDocumentEntity()
    {
        var find = this;
        for (var i = 0; i < ServiceDatabaseConfig.MaxUpwardSearchDocDepth; i++)
        {
            if (find == null)
            {
                return null;
            }
            var doc = find as IEntityMongoDocument;
            if (doc != null)
            {
                return find;
            }
            find = find.parent;
        }
        return null;
    }

    /// <summary>
    /// 打脏
    /// </summary>
    public void SetDirty()
    {
        var entity = this.GetTargetMongoDBDocumentEntity();
        if (entity == null)
        {
            return;
        }
        if (!entity.HasFlag(EntityStatus.IsDBDelete))
        {
            entity.SetFlag(EntityStatus.IsDBSave);
        }
        MongoDBSaveContainerActorSingleton.Current.Enter(entity.InstanceId);
    }

    /// <summary>
    /// 立即存储
    /// </summary>
    public void NowSave()
    {
        var entity = this.GetTargetMongoDBDocumentEntity();
        if (entity == null)
        {
            return;
        }
        MongoDBSaveContainerActorSingleton.Current.NowSave(entity.InstanceId);
    }

}