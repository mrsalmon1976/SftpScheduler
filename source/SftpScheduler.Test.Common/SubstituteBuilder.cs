using AutoBogus;
using NSubstitute;
using System.Collections;
using System.Linq.Expressions;
using System.Reflection;

namespace SftpScheduler.Test.Common
{
    public class SubstituteBuilder<T> where T : class
    {
        private T _instance;

        public SubstituteBuilder()
        {
            _instance = Substitute.For<T>();
        }

        public T Build()
        {
            return _instance;
        }

        public SubstituteBuilder<T> WithProperty<TValue>(Expression<Func<T, TValue>> memberLamda, TValue value)
        {
            // When TValue differs from the property type (e.g. passing a DateTime? for a DateTime property), the compiler
            // wraps the member access in a Convert expression - unwrap it so the property is still found
            Expression body = memberLamda.Body;
            while (body is UnaryExpression unary && (unary.NodeType == ExpressionType.Convert || unary.NodeType == ExpressionType.ConvertChecked))
            {
                body = unary.Operand;
            }

            var memberSelectorExpression = body as MemberExpression;
            if (memberSelectorExpression == null || memberSelectorExpression.Member is not PropertyInfo)
            {
                throw new ArgumentException($"Expression '{memberLamda}' does not refer to a property", nameof(memberLamda));
            }

            {
                var property = (PropertyInfo)memberSelectorExpression.Member;
                {
                    if (!property.CanWrite)
                    {
                        throw new InvalidOperationException("Unable to set property as it is readonly");
                    }

                    if (value == null)
                    {
                        property.SetValue(_instance, value, null);
                    }
                    else if (property.PropertyType.IsEnum)
                    {
                        property.SetValue(_instance, Enum.Parse(property.PropertyType, value.ToString()!));
                    }
                    else
                    {
                        property.SetValue(_instance, value, null);
                    }
                }
            }

            return this;
        }

        public SubstituteBuilder<T> WithRandomProperties()
        {
            var faker = new AutoFaker<T>();
            faker.Populate(_instance);
            return this;
        }


    }
}