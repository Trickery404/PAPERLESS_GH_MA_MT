using AutoMapper;

// Wir brauchen die Namespaces beider 'Document'-Klassen.
// Wir verwenden Aliase, um den Code lesbar zu halten.
using DalEntity = Paperless.RestAPI.Models.Document;
using BlEntity = Paperless.RestAPI.BL.Entities.Document;

namespace Paperless.RestAPI.BL.Mappers
{
    public class MappingProfile : Profile
    {
        public MappingProfile()
        {
            // Definiert eine Regel:
            // "Wenn jemand eine BlEntity in eine DalEntity umwandeln will, tue dies."
            CreateMap<BlEntity, DalEntity>();

            // Definiert die umgekehrte Regel:
            // "Wenn jemand eine DalEntity in eine BlEntity umwandeln will, tue dies."
            CreateMap<DalEntity, BlEntity>();
        }
    }
}
