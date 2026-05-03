using System.ComponentModel.DataAnnotations;
using System.Reflection;
using Microsoft.AspNetCore.Http;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace ServiceDefaults.Middleware;

/// <summary>
/// this is for swashbuckle to custom enum
/// </summary>
public class SwaggerSchemaFilter : ISchemaFilter
{
    public void Apply(IOpenApiSchema model, SchemaFilterContext context)
    {
        if (TryApplyFileUploadSchema(model, context.Type))
        {
            return;
        }

        if (context.Type.IsEnum)
        {
            var enumItems = new List<EnumItem>();
            foreach (
                FieldInfo f in context.Type.GetFields(BindingFlags.Public | BindingFlags.Static)
            )
            {
                if (f.Name == "value__")
                {
                    continue;
                }
                var raw = f.GetRawConstantValue();
                if (raw is null)
                {
                    continue;
                }
                int value = Convert.ToInt32(raw);
                string? description = null;
                var desAttr = f.CustomAttributes.FirstOrDefault(a =>
                    a.AttributeType.Name == "DescriptionAttribute"
                );
                if (desAttr != null)
                {
                    var arg = desAttr.ConstructorArguments.FirstOrDefault();
                    if (arg.Value != null)
                    {
                        description = arg.Value.ToString();
                    }
                }
                // Fallback description to name if still null
                description ??= f.Name;
                enumItems.Add(new EnumItem(f.Name, value, description));
            }
            model.Extensions?["x-enumData"] = new EnumDataExtension(enumItems);
            if (model.Extensions is null && model is OpenApiSchema concrete)
            {
                concrete.Extensions = new Dictionary<string, IOpenApiExtension>();
            }
            model.Extensions?["x-enumData"] = new EnumDataExtension(enumItems);
        }
        else
        {
            if (model.Properties is null || model.Properties.Count == 0)
            {
                return;
            }

            PropertyInfo[] properties = context.Type.GetProperties(
                BindingFlags.Public | BindingFlags.Instance
            );
            foreach (var kvp in model.Properties)
            {
                if (kvp.Value is null)
                {
                    continue;
                }
                PropertyInfo? prop = properties.FirstOrDefault(x =>
                    x.Name.ToCamelCase() == kvp.Key
                );
                if (prop is null)
                {
                    continue;
                }
                bool isRequired = Attribute.IsDefined(prop, typeof(RequiredAttribute));
                if (isRequired && model.Required is not null && !model.Required.Contains(kvp.Key))
                {
                    model.Required.Add(kvp.Key);
                }
            }
        }
    }

    private static bool TryApplyFileUploadSchema(IOpenApiSchema model, Type type)
    {
        if (!IsFileUploadType(type))
        {
            return false;
        }

        if (model is OpenApiSchema schema)
        {
            if (IsFileCollectionType(type))
            {
                schema.Type = JsonSchemaType.Array;
                schema.Format = null;
                schema.Properties?.Clear();
                schema.Required?.Clear();
                schema.Items = new OpenApiSchema { Type = JsonSchemaType.String, Format = "binary" };
                schema.AdditionalProperties = null;
            }
            else
            {
                schema.Type = JsonSchemaType.String;
                schema.Format = "binary";
                schema.Properties?.Clear();
                schema.Required?.Clear();
                schema.Items = null;
                schema.AdditionalProperties = null;
            }
        }

        return true;
    }

    private static bool IsFileUploadType(Type type)
    {
        return typeof(IFormFile).IsAssignableFrom(type)
            || typeof(FormFile).IsAssignableFrom(type)
            || IsFileCollectionType(type);
    }

    private static bool IsFileCollectionType(Type type)
    {
        if (typeof(IFormFileCollection).IsAssignableFrom(type) || typeof(FormFileCollection).IsAssignableFrom(type))
        {
            return true;
        }

        if (type.IsArray)
        {
            return typeof(IFormFile).IsAssignableFrom(type.GetElementType()!);
        }

        return type.GetInterfaces().Any(i =>
            i.IsGenericType
            && i.GetGenericTypeDefinition() == typeof(IEnumerable<>)
            && i.GenericTypeArguments.Length == 1
            && i.GenericTypeArguments[0] == typeof(IFormFile)
        );
    }

    private sealed record EnumItem(string Name, int Value, string? Description);

    private sealed class EnumDataExtension : IOpenApiExtension
    {
        private readonly IReadOnlyList<EnumItem> _items;

        public EnumDataExtension(IReadOnlyList<EnumItem> items)
        {
            _items = items;
        }

        public void Write(IOpenApiWriter writer, OpenApiSpecVersion specVersion)
        {
            writer.WriteStartArray();
            foreach (var item in _items)
            {
                writer.WriteStartObject();
                writer.WritePropertyName("name");
                writer.WriteValue(item.Name);
                writer.WritePropertyName("value");
                writer.WriteValue(item.Value);
                if (!string.IsNullOrWhiteSpace(item.Description))
                {
                    writer.WritePropertyName("description");
                    writer.WriteValue(item.Description);
                }
                writer.WriteEndObject();
            }
            writer.WriteEndArray();
        }
    }
}
