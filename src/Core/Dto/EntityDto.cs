using System.Text.Json.Serialization;

namespace Core.Dto;

[JsonDerivedType(typeof(ProductDto), "product")]
[JsonDerivedType(typeof(CustomerDto), "customer")]
public abstract record EntityDto;
