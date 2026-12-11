using System;
using System.Collections.Generic;
using UnityEngine;

namespace VerityShooter.Utils
{
    public class SimplePool<T> where T : Component
    {
        private readonly Func<T> _factory;
        private readonly Transform _root;
        private readonly Stack<T> _free = new Stack<T>();

        public int Count { get; private set; }

        public SimplePool(Func<T> factory, Transform root, int prewarm = 0)
        {
            _factory = factory;
            _root = root;
            for (int i = 0; i < prewarm; i++)
            {
                T item = Create();
                item.gameObject.SetActive(false);
                _free.Push(item);
            }
        }

        public T Get()
        {
            T item = _free.Count > 0 ? _free.Pop() : Create();
            item.gameObject.SetActive(true);
            return item;
        }

        public void Release(T item)
        {
            if (item == null) return;
            item.gameObject.SetActive(false);
            _free.Push(item);
        }

        private T Create()
        {
            T item = _factory();
            if (item == null) throw new InvalidOperationException("Pool factory returned null");
            item.transform.SetParent(_root, false);
            Count++;
            return item;
        }
    }
}
