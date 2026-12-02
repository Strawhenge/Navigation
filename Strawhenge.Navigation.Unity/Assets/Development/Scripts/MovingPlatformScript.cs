using UnityEngine;

namespace Development
{
    public class MovingPlatformScript : MonoBehaviour
    {
        [SerializeField] Vector3 _direction = Vector3.right;
        [SerializeField] float _distance = 10;
        [SerializeField] float _speed = 2;

        Vector3 _startPosition;
        float _travelled;

        void Awake()
        {
            _startPosition = transform.position;
        }

        void Update()
        {
            if (_distance <= 0 || _speed <= 0 || _direction == Vector3.zero)
                return;
            
            _travelled += _speed * Time.deltaTime;
            var offset = Mathf.PingPong(_travelled, _distance);

            transform.position = _startPosition + _direction.normalized * offset;
        }
    }
}